"""Build the pinned Windows player on a dedicated, manually triggered Unity target."""
import datetime
import gzip
import json
import math
import os
from pathlib import Path
import re
import shutil
import struct
import time
from urllib import error, parse, request
from zipfile import ZipFile

ORG = "https://build-api.cloud.unity3d.com/api/v1/orgs/4674291933911"
PROJECT = ORG + "/projects/5240018a-e89a-427b-a7f1-f87352632e31"
TARGETS = PROJECT + "/buildtargets"
TITLE = "Marai Windows 64"
BRANCH = "codex/marai-royale"
REVISION = os.environ["MARAI_REVISION"]
MACHINE = "win11_micro_v1"


class NoRedirect(request.HTTPRedirectHandler):
    def redirect_request(self, *args):
        return None


opener = request.build_opener(NoRedirect())


def unity(url, data=None, method=None):
    headers = {"Authorization": "Basic " + os.environ["UNITY_BUILD_API_KEY"].strip(),
               "Accept": "application/json", "Content-Type": "application/json"}
    req = request.Request(url, data=json.dumps(data).encode() if data is not None else None,
                          headers=headers, method=method)
    try:
        with opener.open(req, timeout=40) as res:
            body = res.read()
    except error.HTTPError as exc:
        # Return a short validation message, never request headers or signed download URLs.
        message = exc.read(1800).decode("utf-8", errors="replace")
        if re.search(r"token|password|https?://|credential|authorization", message, re.I):
            message = ""
        raise SystemExit(f"Unity HTTP {exc.code} {message[:480]}") from None
    return json.loads(body) if body else None


def reserve():
    plan = unity(ORG + "/billingplan")
    label = str((plan.get("billing") or {}).get("label") or plan.get("billingPlan"))
    if label.lower() not in {"free", "free tier", "teams basic"}:
        raise SystemExit(f"Unrecognized allowance: {label}")
    month = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m")
    rows = unity(ORG + "/builds?per_page=100&showDeleted=true")
    if not isinstance(rows,list) or len(rows)>=100:
        raise SystemExit("Cannot verify organization history")
    minutes = 0
    for row in rows:
        if not row.get("finished"):
            raise SystemExit("Another build is active")
        if str(row.get("created","")).startswith(month):
            seconds = row.get("billableTimeInSeconds")
            if seconds is None:
                seconds = row.get("totalTimeInSeconds")
            if seconds is None:
                raise SystemExit("Unknown usage")
            minutes += math.ceil(float(seconds)/60)
    print(f"{label}: {minutes} minutes used, 40 minutes reserved",flush=True)
    if minutes + 40 > 200:
        raise SystemExit("Insufficient included Windows minutes")


def configure():
    targets=unity(TARGETS)
    pc=next((t for t in targets if t["name"]==TITLE),None)
    if not pc:
        android=unity(TARGETS+"/operacao-zero-v0-6-android")["settings"]
        cfg={k:android[k] for k in ("operatingSystemVersion","operatingSystemSelected","unityVersion")}
        cfg.update(machineTypeLabel=MACHINE,autoBuild=False,autoBuildLatest=False,
                   autoDetectUnityVersion=False,fallbackPatchVersion=False,
                   scm={**android["scm"],"branch":BRANCH},executablename="SuperHeroRoyaleMarai",
                   advanced={"unity":{"preExportMethod":"OZBuild.PrepareWindows"}})
        unity(TARGETS,{"name":TITLE,"platform":"standalonewindows64","enabled":True,"settings":cfg})
        pc=next(t for t in unity(TARGETS) if t["name"]==TITLE)
    url=TARGETS+"/"+parse.quote(pc["buildtargetid"],safe="")
    actual=unity(url)
    c=actual["settings"]
    if (actual["platform"]!="standalonewindows64" or c.get("autoBuild") or
        c.get("machineTypeLabel")!=MACHINE or c["scm"]["branch"]!=BRANCH or
        c.get("unityVersion")!="6000_0_68f1" or
        c["advanced"]["unity"].get("preExportMethod")!="OZBuild.PrepareWindows"):
        raise SystemExit("Windows target settings do not match")
    return url


def diagnose(url):
    headers={"Authorization":"Basic "+os.environ["UNITY_BUILD_API_KEY"].strip()}
    with opener.open(request.Request(url+"/log?redirect=manual",headers=headers),timeout=35) as r:
        raw=r.read()
        if r.status==202:
            external=json.loads(raw)["redirect_url"]
            if parse.urlparse(external).scheme!="https":
                return
            with request.urlopen(external,timeout=60) as log:
                raw=log.read()
    if raw[:2]==bytes([31,139]):
        raw=gzip.decompress(raw)
    lines=[l for l in raw.decode(errors="replace").splitlines() if re.search(r"error CS\d|ERROR:|Caught exception invoking|BuildFailedException|MARAI_WINDOWS_FAIL",l,re.I)
           and not re.search(r"https?://|token|password|credential|api.key",l,re.I)]
    for line in lines[-24:]:
        print(line[:360])


def build():
    url=configure()+"/builds"
    existing=next((r for r in unity(url+"?per_page=25") if r.get("requestedRevision")==REVISION),None)
    if not existing:
        reserve()
        result=unity(url,{"clean":True,"machineTypeLabel":MACHINE,"branch":BRANCH,"commit":REVISION})
        existing=result[0] if isinstance(result,list) else result
    build_url=url+"/"+str(int(existing["build"]))
    for _ in range(68):
        row=unity(build_url)
        if row.get("requestedRevision") not in {None,REVISION} or row.get("lastBuiltRevision") not in {None,"",REVISION}:
            raise SystemExit("Revision mismatch")
        state=row["buildStatus"]
        print("Windows",row["build"],state,flush=True)
        if state=="success" and row.get("lastBuiltRevision")==REVISION:
            return row["links"]["download_primary"]["href"]
        if row.get("finished") or state in {"canceled","cancelled","error","failure","failed"}:
            diagnose(build_url)
            raise SystemExit("Windows build failed")
        time.sleep(30)
    unity(build_url,method="DELETE")
    raise SystemExit("Reserved build window exceeded")


def package(url):
    if parse.urlparse(url).scheme!="https":
        raise SystemExit("Invalid package URL")
    with request.urlopen(url,timeout=110) as stream, open("unity-output.zip","wb") as dst:
        shutil.copyfileobj(stream,dst)
    with ZipFile("unity-output.zip") as src, ZipFile("Marai-Windows-x64.zip","w") as out:
        if src.testzip():
            raise SystemExit("Corrupt Unity build archive")
        files=src.namelist()
        dll=next(p for p in files if Path(p).name=="UnityPlayer.dll")
        folder=dll[:-len("UnityPlayer.dll")]
        exes=[p for p in files if p.startswith(folder) and "/" not in p[len(folder):] and
              p.lower().endswith(".exe") and p[:-4]+"_Data/globalgamemanagers" in files]
        if len(exes)!=1:
            raise SystemExit("Windows player or its data directory missing")
        exe=src.read(exes[0])
        pos=int.from_bytes(exe[60:64],"little")
        if exe[:2]!=b"MZ" or exe[pos:pos+6]!=b"PE\0\0\x64\x86":
            raise SystemExit("Executable is not Windows AMD64")
        prefix=exes[0][:-4]+"_Data/StreamingAssets/"
        if not any(p.startswith(prefix) and p.endswith("Marai-Teste.txt") for p in files):
            raise SystemExit("Missing Unity match test results")
        for item in src.infolist():
            name=item.filename
            if not name.startswith(folder) or item.is_dir():
                continue
            short=name[len(folder):]
            if any(s in short for s in ("BackUpThisFolder","BurstDebugInformation","_DoNotShip")):
                continue
            if ".." in Path(short).parts or short.startswith(("/","\\")):
                raise SystemExit("Invalid file path")
            out.writestr(short,src.read(item),compress_type=8)
        print("Verified Windows executable",Path(exes[0]).name)


if __name__=="__main__":
    package(build())
