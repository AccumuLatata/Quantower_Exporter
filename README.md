# Quantower Closed-State Exporter

Dieser Stand zeichnet die geschlossenen Staende von RJBO, Trend Counter und Elliott aus Quantower auf. Er handelt nicht.

Quantower auf ALTrading hat keine Schnittstelle, ueber die ein Bot die laufenden Indikatoren von aussen lesen kann. Der Exporter laeuft deshalb als Indikator innerhalb von Quantower und schreibt `btc-closed.jsonl`.

## Lokal pruefen

```bash
dotnet test Exporter.sln
```

Die Tests brauchen kein Quantower. Sie pruefen Balkenschluss, Zusammenfuehrung der drei Staende, Frische, Dateiausgabe und dass der laufende 5m-Balken nicht in den Trend-Counter-Stand eingeht.

## Auf ALTrading bauen

Voraussetzung: .NET SDK und Quantower. Der Indikatorordner ist `C:\Quantower\Settings\Scripts\Indicators`.

Zuerst den Quantower-API-Pfad pruefen. Der Versionsordner aendert sich, und `v1.147.17` enthaelt die Datei oft nicht. TD Sequential auf diesem Rechner nutzte `v1.147.14`:

```powershell
Get-ChildItem -Path C:\Quantower -Recurse -Filter TradingPlatform.BusinessLayer.dll |
  Select-Object FullName, Length, LastWriteTime
```

Dann bauen. Ohne `-p:QuantowerBin` sucht der Build selbst unter `C:\Quantower\TradingPlatform\*\bin` und nimmt die Datei, wenn genau eine gefunden wird. Liegen mehrere Versionen mit dieser DLL, `QuantowerBin` auf den `bin`-Ordner der gewollten Datei setzen:

```powershell
dotnet build src\Exporter.Quantower\Exporter.Quantower.csproj -c Release -p:QuantowerBin="C:\Quantower\TradingPlatform\v1.147.14\bin"
```

Wenn die API-DLL fehlt, bricht der Build jetzt ab. Eine erfolgreiche `Exporter.Quantower.dll` liegt unter `src\Exporter.Quantower\bin\Release\net10.0-windows\` und ist deutlich groesser als 4 KB. 4 KB bedeutet, dass der Indikator nicht einkompiliert wurde und in Quantower nicht erscheint.

Diese drei Dateien nach `C:\Quantower\Settings\Scripts\Indicators\` kopieren:

- `Exporter.Quantower.dll`
- `Exporter.Core.dll`
- `TDSequential.Engine.dll`

Quantower vollstaendig beenden und neu starten. Den Indikator nicht unter Custom Scripts suchen. Im normalen Indikator-Dialog nach `BTC Closed Exporter` suchen und auf die drei Charts legen. Die Rolle kommt vom Chartzeitraum: 1m liest RJBO, 5m rechnet Trend Counter, 30m liest Elliott. Eine falsche Rolle-Einstellung wird ignoriert.

Die Ausgabe liegt unter `C:\Users\frich\Documents\QuantowerExport\btc-closed.jsonl`.

Der genaue Plan steht in [docs/EXPORTER.md](docs/EXPORTER.md).

Die korrigierten Forschungshypothesen stehen in [docs/HYPOTHESEN.md](docs/HYPOTHESEN.md). Sie sind keine Handelsregeln.

Der Plan, RJBO2 in diese Forschung zu übernehmen, steht in [docs/RJBO2-PLAN.md](docs/RJBO2-PLAN.md). Die neuen Leseregeln darin sind noch nicht eingefroren.
