import argparse
from datetime import datetime, timezone
import json
from pathlib import Path

from .backend import Backend
from .loop import LoopConfig, LoopError, run
from .repair import CodexRepair, RepairError


def main(argv=None):
    parser = argparse.ArgumentParser(description="AutoFixLoop: lint → Unity batch → kontrole → Codex, maks. 3 rundy.")
    parser.add_argument("--repo", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--plan", type=Path, default=Path("Docs/Plan/PlanSceny/ogrod.plan.json"))
    parser.add_argument("--rejestr", type=Path, default=Path("Docs/Plan/PlanSceny/assety.json"))
    parser.add_argument("--unity", type=Path, required=True, help="Plik wykonywalny Unity; nie uruchamia GUI.")
    parser.add_argument("--batch-config", type=Path, required=True, help="Kalibracja kamer i ścieżki makiet.")
    parser.add_argument("--rundy", type=int, choices=(1, 2, 3), default=3)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--review", type=Path, default=Path("/workspace/koordynacja/review/autofix"))
    args = parser.parse_args(argv)
    repo = args.repo.resolve()
    try:
        paths = [repo / p for p in (args.plan, args.rejestr)]
        if any(p.is_symlink() or any(parent.is_symlink() for parent in p.parents) for p in paths):
            raise LoopError("Dowiązania w ścieżkach planu i rejestru są zabronione.")
        paths = [p.resolve() for p in paths]
        if any(not p.is_relative_to(repo / "Docs/Plan/PlanSceny") or p.suffix != ".json" for p in paths):
            raise LoopError("Dozwolone są wyłącznie plan i rejestr JSON w Docs/Plan/PlanSceny.")
        if len(set(paths)) != 2:
            raise LoopError("Plan i rejestr muszą być różnymi plikami.")
        protected = [repo / "Docs/Plan/Architektura_mapy_v3", repo / "Assets/Scenes/MojOgrodekSprite.unity"]
        protected += list(repo.glob("Assets/Editor/T52V3*.cs"))
        run_id = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H-%M-%S-%fZ")
        output = args.output or repo / "Docs/Evidence/AutoFix" / run_id
        batch_config = json.loads(args.batch_config.read_text(encoding="utf-8"))
        config = LoopConfig(repo, paths, protected, output.resolve(), args.review.resolve(), args.rundy)
        backend = Backend(repo, *paths, args.unity, batch_config)
        repair = CodexRepair(repo, paths)
        result = run(config, backend, repair)
        print(f"AutoFixLoop: {result['status']}. {result['powod']}")
        print(f"Dowody: {config.output}")
        return 0 if result["status"] == "0 FAIL" else 1
    except (LoopError, RepairError) as error:
        print(f"AutoFixLoop: przerwano. {error}")
    except (OSError, ValueError, TypeError):
        print("AutoFixLoop: przerwano. Nieprawidłowe wejście lub niedostępny plik konfiguracji.")
    return 2


if __name__ == "__main__":
    raise SystemExit(main())
