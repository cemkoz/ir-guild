# IR Guild

A dynasty-and-industry game set in Britain, 1770–1914. Original game; inspired by genre mechanics only.

- Plan and design docs: [`docs/plan/`](docs/plan/README.md)
- External research team brief: [`docs/plan/handoff/gemini/`](docs/plan/handoff/gemini/README.md)

Status: Phase 0 (foundations): deterministic C# sim core, headless CLI, tests, data schemas, CI.

```bash
dotnet test
dotnet run --project src/IRGuild.Sim.Cli -- run --seed 42 --years 100
```

- Working instructions for agents: [`CLAUDE.md`](CLAUDE.md) · sim API: [`CONTRACT.md`](CONTRACT.md) · decisions: [`docs/decisions/`](docs/decisions/)
