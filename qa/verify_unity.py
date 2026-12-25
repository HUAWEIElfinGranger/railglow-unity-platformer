r"""Unity 2022.3.62f3, Windows x64. Run checks on copies, never on a live project.
Example: python qa/verify_unity.py "D:\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe"
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import time
from datetime import datetime

HERE = Path(__file__).resolve().parent
SOURCE = HERE.parent

def require(value, reason):
    if not value:
        raise RuntimeError(reason)

def digest(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()

def main():
    parser = argparse.ArgumentParser(description="Railglow / Unity Editor & Play Mode")
    parser.add_argument("editor", type=Path, help="Unity 2022.3.62f3 Unity.exe")
    parser.add_argument("--work", type=Path, default=None, help="Parent directory for a unique test copy")
    parser.add_argument("--prepare-only", action="store_true", help="Verify source and prepare copies only")
    parser.add_argument("--skip-build", action="store_true")
    args = parser.parse_args()
    editor = args.editor.resolve()
    if not args.prepare_only:
        require(editor.is_file() and editor.name.lower() == "unity.exe","Install Unity 2022.3.62f3 and supply Unity.exe")
    if (SOURCE/"SHA256SUMS.txt").exists():
        for line in (SOURCE/"SHA256SUMS.txt").read_text(encoding="utf-8-sig").splitlines():
            h, name = line.split("  ",1)
            file=(SOURCE/name).resolve()
            require(SOURCE in file.parents and digest(file)==h, "Source mismatch: "+name)
    root = Path(tempfile.mkdtemp(prefix="railQA-",dir=args.work)).resolve()
    print("QA directory",root,flush=True)
    qa=root/"qa"
    qa.mkdir()
    for n in range(1,7):
        shutil.copy2(HERE/("route%d.csv"%n),qa)
    for mode in ("starter","reference"):
        for part in ("Assets","Packages","ProjectSettings"):
            shutil.copytree(SOURCE/mode/part,root/mode/part)
        require("2022.3.62f3" in (root/mode/"ProjectSettings/ProjectVersion.txt").read_text(),"Unexpected editor target")

    def add_harness(mode):
        scripts=root/mode/"Assets"/"Editor"
        scripts.mkdir(exist_ok=True)
        shutil.copy2(HERE/"RailPlayCheck.cs",scripts/"RailPlayCheck.cs")
    if args.prepare_only:
        add_harness("starter")
        add_harness("reference")
        print("PREPARED ONLY. Editor was not launched.")
        return

    records=[]
    def stage(mode,method,tag,expected,play=False):
        log=root/(tag+".log")
        command=[str(editor),"-batchmode","-projectPath",str(root/mode),"-buildTarget","win64","-logFile",str(log)]
        if not play:
            command+=["-quit"]
            if method=="RailBuild.Verify":
                command+=["-nographics"]
        command+=["-executeMethod","Railglow.EditorTools."+method]
        print(datetime.now().isoformat(timespec="seconds"),tag,flush=True)
        start=time.monotonic()
        proc=subprocess.run(command,stdout=subprocess.DEVNULL,stderr=subprocess.STDOUT,timeout=720,cwd=root)
        txt=log.read_text(encoding="utf-8",errors="replace") if log.exists() else ""
        marks=[line.strip() for line in txt.splitlines() if line.startswith(("RAIL_","RAILGLOW_"))]
        for line in marks:print(line[:165],flush=True)
        errors=re.findall(r"(?mi)^.*(?:error CS\d{4}|UnassignedReferenceException|NullReferenceException|MissingReferenceException|RAIL_PLAY_FAIL|scripts have compiler errors|no valid Unity Editor license|Licensing initialization failed|batchmode.*failure).*$",txt)
        record=dict(stage=tag,exit=proc.returncode,markers=marks,seconds=round(time.monotonic()-start,2),
                    editor_version_verified="2022.3.62f3" in txt,errors=len(errors))
        records.append(record)
        (root/"checks.json").write_text(json.dumps(records,indent=2),encoding="utf-8")
        if errors:
            print("Check local log for errors:",log.name,"count",len(errors))
        require(proc.returncode==0 and not errors and "2022.3.62f3" in txt and any(expected in line for line in marks),
                "Failed or missing evidence for "+tag+". See local log "+log.name)
        if play:
            count=3 if mode=="starter" else 13
            files=sorted(root.glob(mode+"-*.bgra"))
            require(len(files)==count and all(p.stat().st_size==480*270*4 for p in files),"missing texture evidence")
            require(len({digest(f) for f in files})>=count//2+1,"unexpected repeated textures")
            require(any("RAIL_LIVE_FRAME "+mode in m for m in marks),"no live Game frame")
            require(len([m for m in marks if m.startswith("RAIL_ROUTE ")])==(1 if mode=="starter" else 6),"stage count")
        print(tag,"PASS",flush=True)

    stage("reference","RailBuild.Verify","reference-verify","RAILGLOW_EDITOR_PASS")
    for mode,steps in (("starter",199),("reference",1271)):
        if mode=="reference" and not args.skip_build:
            stage("reference","RailBuild.Build","reference-build","RAILGLOW_BUILD_PASS")
            exe=root/"reference/Build/Railglow.exe"
            require(exe.is_file() and (exe.parent/"Railglow_Data"/"globalgamemanagers").is_file(),"incomplete Windows player")
            player_log=root/"player.log"
            player=subprocess.Popen([str(exe),"-batchmode","-screen-fullscreen","0","-screen-width","960","-screen-height","540","-logFile",str(player_log)],cwd=exe.parent)
            try:
                ready=False
                for i in range(50):
                    time.sleep(1)
                    require(player.poll() is None,"Windows player closed before ready")
                    txt=player_log.read_text(encoding="utf8",errors="ignore") if player_log.is_file() else ""
                    require(not re.search(r"(?i)(NullReferenceException|MissingReferenceException|couldn't load|fatal error|unhandled exception|crashed)",txt),"Player error")
                    if "2022.3.62f3" in txt and ("UnloadTime" in txt or "Unload unused" in txt) and i>5:
                        ready=True
                        break
                require(ready,"No loaded player scene reported in log")
                print("WINDOWS_PLAYER_BOOT_PASS",flush=True)
                records.append(dict(stage="player-startup",scene_ready=True,player_sha256=digest(exe)))
            finally:
                if player.poll() is None:
                    player.terminate()
                    player.wait(timeout=30)
        add_harness(mode)
        stage(mode,"RailPlayCheck.Run",mode+"-play","RAIL_PLAY_PASS %s ticks=%d"%(mode,steps),True)
    print("RAILGLOW_UNITY_SUITE_PASS",flush=True)

if __name__=="__main__":
    main()

