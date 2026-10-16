#!/usr/bin/env python3
"""Fałszywe Unity do testów runnera. Sterowanie zmiennymi środowiskowymi:

FAKE_UNITY_PLAN     lista kodów wyjścia kolejnych wywołań, np. "137,0" (domyślnie "0")
FAKE_UNITY_COUNTER  plik licznika wywołań (wymagany przy planie > 1 elementu)
FAKE_UNITY_XML      pass | fail | none | broken | empty (domyślnie pass)
FAKE_UNITY_LOG      dodatkowy tekst dopisywany do -logFile
FAKE_UNITY_SLEEP    sekundy snu przed zakończeniem
FAKE_UNITY_EVENTS   plik, do którego dopisywane są linie "start <t>" / "end <t>"
FAKE_UNITY_ENVDUMP  plik, do którego zapisuje JSON z HOME/DISPLAY/argv
"""
import json
import os
import sys
import time

argv = sys.argv[1:]


def opt(name):
    if name in argv:
        i = argv.index(name)
        return argv[i + 1] if i + 1 < len(argv) else None
    return None


events = os.environ.get("FAKE_UNITY_EVENTS")
if events:
    with open(events, "a") as fh:
        fh.write(f"start {time.time():.4f} {os.getpid()}\n")

counter = os.environ.get("FAKE_UNITY_COUNTER")
n = 0
if counter:
    try:
        n = int(open(counter).read().strip() or 0)
    except FileNotFoundError:
        n = 0
    with open(counter, "w") as fh:
        fh.write(str(n + 1))
plan = [int(x) for x in os.environ.get("FAKE_UNITY_PLAN", "0").split(",")]
rc = plan[min(n, len(plan) - 1)]

dump = os.environ.get("FAKE_UNITY_ENVDUMP")
if dump:
    with open(dump, "w") as fh:
        json.dump({"HOME": os.environ.get("HOME"), "DISPLAY": os.environ.get("DISPLAY"),
                   "UNITY_BATCH_RUNNER": os.environ.get("UNITY_BATCH_RUNNER"), "argv": argv}, fh)

log = opt("-logFile")
if log:
    with open(log, "a") as fh:
        fh.write("[Licensing::Module] Trying to connect to existing licensing client channel...\n")
        fh.write(os.environ.get("FAKE_UNITY_LOG", "") + "\n")

time.sleep(float(os.environ.get("FAKE_UNITY_SLEEP", "0")))

PASS_XML = """<?xml version="1.0" encoding="utf-8"?>
<test-run id="2" testcasecount="2" result="Passed" total="2" passed="2" failed="0" inconclusive="0" skipped="0" asserts="0" engine-version="3.5.0.0" clr-version="4.0" start-time="2026-10-16 12:00:00Z" end-time="2026-10-16 12:00:01Z" duration="1.25">
  <test-suite type="Assembly" name="Smoke.dll" result="Passed" total="2" passed="2" failed="0">
    <test-case id="1" name="A" fullname="Smoke.Tests.A" result="Passed" duration="0.5"/>
    <test-case id="2" name="B" fullname="Smoke.Tests.B" result="Passed" duration="0.75"/>
  </test-suite>
</test-run>
"""
FAIL_XML = """<?xml version="1.0" encoding="utf-8"?>
<test-run id="2" testcasecount="3" result="Failed(Child)" total="3" passed="2" failed="1" inconclusive="0" skipped="0" duration="2.5">
  <test-suite type="Assembly" name="Smoke.dll" result="Failed" total="3" passed="2" failed="1">
    <test-case id="1" name="A" fullname="Smoke.Tests.A" result="Passed" duration="0.5"/>
    <test-case id="2" name="B" fullname="Smoke.Tests.B" result="Passed" duration="0.5"/>
    <test-case id="3" name="Zepsuty" fullname="Smoke.Tests.Zepsuty" result="Failed" duration="1.5">
      <failure>
        <message><![CDATA[  Expected: 4
  But was:  5
]]></message>
        <stack-trace><![CDATA[at Smoke.Tests.Zepsuty () [0x00001] in Assets/Tests/Smoke.cs:12
]]></stack-trace>
      </failure>
    </test-case>
  </test-suite>
</test-run>
"""
SKIP_XML = """<?xml version="1.0" encoding="utf-8"?>
<test-run id="2" testcasecount="3" result="Passed" total="3" passed="2" failed="0" inconclusive="0" skipped="1" duration="1.0">
  <test-suite type="Assembly" name="Smoke.dll" result="Passed" total="3" passed="2" failed="0" skipped="1">
    <test-case id="1" name="A" fullname="Smoke.Tests.A" result="Passed" duration="0.5"/>
    <test-case id="2" name="B" fullname="Smoke.Tests.B" result="Passed" duration="0.5"/>
    <test-case id="3" name="Gpu" fullname="Smoke.Tests.Gpu" result="Skipped" label="Ignored" duration="0">
      <reason><message><![CDATA[Brak GPU]]></message></reason>
    </test-case>
  </test-suite>
</test-run>
"""
INCONCLUSIVE_XML = SKIP_XML.replace('inconclusive="0" skipped="1"', 'inconclusive="1" skipped="0"', 1).replace(
    'result="Skipped" label="Ignored"', 'result="Inconclusive"')
results = opt("-testResults")
kind = os.environ.get("FAKE_UNITY_XML", "pass")
if results and rc not in (137, -9) and kind != "none":
    with open(results, "w") as fh:
        fh.write({"pass": PASS_XML, "fail": FAIL_XML, "skip": SKIP_XML, "inconclusive": INCONCLUSIVE_XML, "broken": "<test-run total=", "empty":
                  '<test-run total="0" passed="0" failed="0" result="Passed" duration="0"/>'}[kind])

if events:
    with open(events, "a") as fh:
        fh.write(f"end {time.time():.4f} {os.getpid()}\n")
if rc < 0:  # prawdziwy sygnał, np. -9 = SIGKILL jak od OOM killera
    os.kill(os.getpid(), -rc)
sys.exit(rc)
