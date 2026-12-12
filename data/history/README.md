# data/history — Historical Data Atlas

Owned by the external (Gemini) research team, audited by Claude Research. See
[`docs/plan/handoff/gemini/`](../../docs/plan/handoff/gemini/README.md) for the brief and
[`data/schemas/history/`](../schemas/history/) for the machine-checkable schemas.

Layout: `series/<id>.yaml`, plus `goods.yaml`, `recipes.yaml`, `technologies.yaml`, `events.yaml`,
`debates.yaml` (optionally inside a per-task subfolder, e.g. `t1-cotton/events.yaml`).

Validate before opening a PR: `pip install jsonschema pyyaml && python3 tools/validate_data.py`.

The sim never reads this folder directly. Game values in `data/game/` cite it with
`"calibration": "historical:<series id>"` once calibrated.
