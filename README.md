# Quantower Closed-State Exporter

Dieser Stand zeichnet die geschlossenen Staende von RJBO, Trend Counter und Elliott aus Quantower auf. Er handelt nicht.

Quantower auf ALTrading hat keine Schnittstelle, ueber die ein Bot die laufenden Indikatoren von aussen lesen kann. Der Exporter laeuft deshalb als Indikator innerhalb von Quantower und schreibt `btc-closed.jsonl`.

## Lokal pruefen

```bash
dotnet test Exporter.sln
```

Die Tests brauchen kein Quantower. Sie pruefen Balkenschluss, Zusammenfuehrung der drei Staende, Frische, Dateiausgabe und dass der laufende 5m-Balken nicht in den Trend-Counter-Stand eingeht.

## Auf ALTrading bauen

Voraussetzung: .NET SDK und Quantower 1.147.17.

```powershell
dotnet build src\Exporter.Quantower\Exporter.Quantower.csproj -c Release -p:QuantowerBin="C:\Quantower\TradingPlatform\v1.147.17\bin"
```

Danach `Exporter.Quantower.dll`, `Exporter.Core.dll` und `TDSequential.Engine.dll` nach `C:\Quantower\Settings\Scripts\Indicators\` kopieren. Den Indikator `BTC Closed Exporter` auf die drei Charts legen:

- 1m, Rolle 0
- 5m, Rolle 1
- 30m, Rolle 2

Die Ausgabe liegt unter `C:\Users\frich\Documents\QuantowerExport\btc-closed.jsonl`.

Der genaue Plan steht in [docs/EXPORTER.md](docs/EXPORTER.md).
