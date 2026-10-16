"""Adaptery rzeczywistych narzędzi; brak wyniku nigdy nie jest zielonym testem."""
import importlib.util
import json
import os
from pathlib import Path
import subprocess
import sys

from .launch import LOCK
from .loop import LoopError
from .reports import batch_findings, lint_findings, write_json


class Backend:
    def __init__(self, repo, plan, registry, unity, batch_config, runner=subprocess.run):
        self.repo, self.plan, self.registry = repo, plan, registry
        self.unity, self.batch_config, self.runner = unity, batch_config, runner

    def lint(self, round_dir):
        spec = importlib.util.spec_from_file_location("scene_logic_lint", self.repo / "Tools/SceneLogicLint/scene_logic_lint.py")
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        plan = json.loads(self.plan.read_text(encoding="utf-8"))
        registry = json.loads(self.registry.read_text(encoding="utf-8"))
        if not registry:
            raise LoopError("Rejestr assetów jest pusty; nie wolno pominąć kontroli skali i pochodzenia.")
        layout = plan["layout_ogrodu"]
        stages = [0] + [o.get("zakup", 0) for o in layout["obiekty"]]
        stages += [p.get("od_zakupu", 0) for p in layout.get("sciezki", [])]
        raw = {str(stage): module.lint(plan, registry, stage).wpisy for stage in range(max(stages) + 1)}
        write_json(round_dir / "lint.json", raw)
        return lint_findings(raw, plan)

    def render_and_check(self, round_dir):
        config = dict(self.batch_config)
        if config.get("testBuildApproved") is not True or config.get("calibrated") is not True:
            raise LoopError("Batch wymaga jawnego testBuildApproved=true oraz calibrated=true.")
        for name in ("ShadowContact", "DepthRule", "ZoomSheet"):
            if not (self.repo / "Assets/Editor/Quality" / name).is_dir():
                raise LoopError(f"Brak {name} z PR #39/#44/#42; Unity nie uruchomiono.")
        config.update(plan=str(self.plan), registry=str(self.registry), outputDir=str(round_dir.resolve()))
        config["views"] = [dict(view, mockup=str((self.repo / view["mockup"]).resolve()))
                           for view in config.get("views", [])]
        config_path = round_dir / "batch-config.json"
        write_json(config_path, config)
        command = ["flock", str(LOCK), sys.executable, str(Path(__file__).with_name("launch.py")),
                   "--unity", str(self.unity), "--project", str(self.repo), "--config", str(config_path.resolve())]
        # flock czeka na Codexa-1. Sprawdzenie pamięci i procesów następuje już pod lockiem.
        code = self.runner(command, env=dict(os.environ, HOME="/home/box", LC_ALL="C"),
                           stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=False).returncode
        if code == 75:
            raise LoopError("Unity nie uruchomiono: dostępna pamięć ≤4 GiB lub trwa inny proces Unity.")
        if code:
            raise LoopError("Unity batch nie ukończył renderu i kontroli; brak zgody na PASS.")
        manifest = round_dir / "batch-result.json"
        if not manifest.is_file():
            raise LoopError("Unity nie zapisało batch-result.json; brak zgody na PASS.")
        plan = json.loads(self.plan.read_text(encoding="utf-8"))
        batch = json.loads(manifest.read_text(encoding="utf-8"))
        try:
            return batch_findings(batch, plan, round_dir)
        except (ValueError, KeyError, TypeError, OSError):
            raise LoopError("Brak lub nieprawidłowy raport kontroli obrazu; brak zgody na PASS.") from None
