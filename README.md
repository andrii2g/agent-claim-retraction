# Agent Claim Retraction

The Observer discovers that Maya’s booking was for **last week’s** pottery workshop. Which sentences should the Writer remove from Saturday’s bulletin?

This offline C# simulation follows five claims through four observations and one withdrawal. The Writer retracts two claims and keeps three. **C3 survives** because Leo independently confirmed his glazing demonstration.

![Evidence map after O1 is withdrawn. C1 and C2 lose support. C3 keeps an independent path through O2. C4 and C5 remain supported.](examples/evidence.svg)

## Try the replay

Open [the example report](examples/report.html) in a browser. On GitHub, download the raw HTML file first. The entire replay is in that file, including its styles, diagrams and JavaScript.

1. Open **Decision log** and expand **C3**.
2. Go back one event. Both Maya’s booking and Leo’s confirmation support the claim.
3. Advance to event 5. Only Leo’s confirmation remains active. Compare C3 with **C2**, where a livestream commitment alone cannot establish that Maya will demonstrate.
4. Switch to **Bulletins** for the revised text or **Evidence map** to trace the remaining paths. **Replay** runs all five events from the beginning.

## Run from source

Use the .NET 10 SDK and a browser with JavaScript enabled. Both projects use the standard library. The simulation needs no service, model downloads or API keys.

From the repository root, run

```sh
dotnet run --project src/AgentClaimRetraction
```

The program prints the event history and writes two files under `output/` in the current directory.

- `report.html` contains the interactive report, initially showing the final withdrawal.
- `evidence.svg` shows the last state of the evidence graph.

To verify the implementation, run the dependency-free test executable. It returns a nonzero exit code if any check fails.

```sh
dotnet run --project tests/AgentClaimRetraction.Tests
```

## How the Writer decides

[The scenario](scenarios/pottery-workshop.json) declares observations, candidate claims and ordered events. The Observer records or withdraws one observation per event. The Writer then checks every claim against the active observations and saves a snapshot with reasons for each decision. The browser displays these snapshots.

Every observation **within** a support set is required (AND). **Any one** complete set is sufficient (OR). The declaration `[["O1", "O3"]]` therefore has a different meaning from `[["O1"], ["O3"]]`.

| Claim | Support | Decision after O1 is withdrawn |
| --- | --- | --- |
| C1 · Maya will demonstrate wheel throwing. | O1 | Retract. The only booking evidence is gone. |
| C2 · Maya’s demonstration will be livestreamed. | O1 AND O3 | Retract. O3 covers streaming, but Maya’s appearance still needs O1. |
| C3 · The workshop includes a live demonstration. | O1 OR O2 | Retain. Leo’s confirmation alone is sufficient. |
| C4 · Leo’s demonstration will be livestreamed. | O2 AND O3 | Retain. Both required observations remain active. |
| C5 · Doors open at 9 AM. | O4 | Retain. The venue manager’s information is unaffected. |

**Retraction means the evidence is insufficient.** The Writer has no basis to announce that Maya cancelled. The exercise demonstrates a small part of [Jon Doyle’s truth maintenance work](https://dspace.mit.edu/entities/publication/5377b306-4ecc-4687-b1f5-78cbb4a0543a). The scenario supplies the support sets explicitly, and only observations can support claims.

## Change the evidence

For a second experiment, append this event to the `events` array and rerun the application. The JSON is embedded during the build.

```json
{
  "type": "withdraw",
  "observationId": "O2",
  "reason": "Leo’s confirmation belongs to a different workshop."
}
```

C3 now loses its last alternative, and C4 loses a required observation. Only the opening time remains in the bulletin.
