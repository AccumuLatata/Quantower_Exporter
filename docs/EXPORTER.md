# Plan: Exporter fuer geschlossene Indikatorstaende

Stand 22. Dezember 2026. Der Exporter sendet keine Orders.

## Warum innerhalb von Quantower

Der Zugangstest auf ALTrading hat gezeigt: Quantower oeffnet keine lokale Schnittstelle. RJBO, TD Sequential und Elliott halten ihren Stand im Prozess. Der Exporter ist deshalb ein Quantower-Indikator. Er wird auf jeden der drei Charts gelegt.

## Charts auf ALTrading

| Chart | Indikator | Rolle im Exporter |
| --- | --- | --- |
| 1m | RJBO v5 | aus dem 1m-Zeitraum |
| 5m | TD Sequential | aus dem 5m-Zeitraum |
| 30m | Elliott Wave | aus dem 30m-Zeitraum |

Symbol im Workspace: `BTCUSDT_SWAP` ueber Bybit V5.

## Wann eine Zeile entsteht

Ein Balken gilt als geschlossen, sobald der naechste Balken eroeffnet. Der neueste Balken bleibt der laufende Balken und geht nicht in den Stand ein.

Bei jedem solchen Schluss schreibt der Exporter eine Zeile nach `btc-closed.jsonl`. Die Zeile enthaelt den letzten geschlossenen Stand aller drei Indikatoren, nicht nur den des Charts, der gerade geschlossen hat.

Waehrend Quantower die Historie laedt, wird kein Live-Schluss geschrieben.

## Woher der Stand kommt

**RJBO, 1m.** Der Exporter sucht die schon laufende Instanz `RJBO v5` auf demselben Chart. Eine zweite RJBO-Instanz wird nicht gestartet, weil sie andere Einstellungen haette. Der Linienname entscheidet den Vertrag. Alter RJBO: Linie 0 `S1 Score`, Linie 1 `S2 Score`, Linie 5 `Zone Active`. RJBO2: Linie 0 `Decision Confidence`, Linie 1 `Diagnostic Score`, Linie 5 `Phase Active`, Linie 6 `Breakout Score`. Confidence wird nicht als `s1Score` gespeichert. Decision, Phase, Boundary, Marker und EvidenceQuality liest der Exporter erst, wenn RJBO2 sie als Linien 7 bis 11 mit den Namen `Decision`, `Phase`, `Boundary`, `Decision Marker` und `Evidence Quality` veroeffentlicht. Bis dahin ist eine RJBO2-Zeile nicht `complete`. Orderflow misst der Exporter selbst ueber `Symbol.NewLast`: Trade-Anzahl, Kaufvolumen, Verkaufsvolumen, Delta. Ohne Trade auf dem geschlossenen Balken ist die Zeile unvollstaendig.

**Trend Counter, 5m.** TD Sequential legt den Stand nicht auf eine lesbare Linie. Der Exporter rechnet die geschlossenen 5m-Balken mit derselben Engine nach, Kopie von SPEC-1.0. Der laufende Balken bleibt draussen. Ausgegeben werden Setup, Countdown, Recycle und die aktiven TDST-Linien. Die Risk-Linie bleibt gesetzt, solange der geschlossene Balken zwischen ihrem Start und `EndBar` liegt. `riskPrice` und `riskDirection` sind die zuletzt begonnene aktive Risk-Linie. `activeRiskBuy` und `activeRiskSell` bleiben getrennt, falls beide Seiten noch aktiv sind.

**Elliott, 30m.** Der Chart veroeffentlicht die gewaehlte Lesart in `SharedCounts`, aber erst beim Zeichnen. Nach einem 30m-Schluss wartet der Exporter auf weitere Zeichnungen, bis der Stand da ist. Findet der genaue Symbol- und Periodenschluessel nichts, nimmt er den veroeffentlichten 30m-Stand desselben Symbols.

## Frische

Ein Stand ist veraltet, wenn seit dem Open seines geschlossenen Balkens mehr als zwei Perioden dieses Indikators vergangen sind. Elliott auf 30m wird also nicht an der 1m-Uhr gemessen.

Eine Zeile ist `complete`, wenn RJBO gefunden wurde, der erkannte Linienvertrag vollstaendig gelesen ist, Orderflow da ist, Elliott veroeffentlicht ist und kein Stand veraltet ist.

## Was der Exporter nicht tut

- Keine Order, kein Hebel, kein Zugriff auf das AI-Subaccount.
- Kein Ersatz aus CSV, Alert, Screenshot oder blossem Kurs.
- Keine Strategieregel.

## Einbau auf ALTrading

1. Quantower ist Version 1.147.17 unter `C:\Quantower\TradingPlatform\v1.147.17`.
2. Auf ALTrading den API-Pfad suchen. `v1.147.17` enthaelt `TradingPlatform.BusinessLayer.dll` oft nicht; TD Sequential nutzte `v1.147.14`:

```powershell
Get-ChildItem -Path C:\Quantower -Recurse -Filter TradingPlatform.BusinessLayer.dll
dotnet build src\Exporter.Quantower\Exporter.Quantower.csproj -c Release -p:QuantowerBin="C:\Quantower\TradingPlatform\v1.147.14\bin"
```

3. `Exporter.Quantower.dll` aus `src\Exporter.Quantower\bin\Release\net10.0-windows\` muss deutlich groesser als 4 KB sein. Dann `Exporter.Quantower.dll`, `Exporter.Core.dll` und `TDSequential.Engine.dll` nach `C:\Quantower\Settings\Scripts\Indicators\` kopieren. `ElliottWave.Core.dll` nicht ersetzen. Im Indikator-Dialog nach `BTC Closed Exporter` suchen, nicht unter Custom Scripts.
4. Quantower neu starten oder die Indikatoren neu laden.
5. Auf den 1m-Chart `BTC Closed Exporter` legen. Der 1m-Zeitraum liest RJBO.
6. Auf den 5m-Chart denselben Indikator legen. Der 5m-Zeitraum rechnet Trend Counter.
7. Auf den 30m-Chart denselben Indikator legen. Der 30m-Zeitraum liest Elliott.
Die Rolle-Einstellung darf falsch stehen. Der Chartzeitraum entscheidet, damit ein 5m-Schluss RJBO nicht ueberschreibt und ein 30m-Schluss Elliott nicht auslaesst.
8. Ausgabeordner bleibt `C:\Users\frich\Documents\QuantowerExport`.

## Abnahme

Nach den ersten Live-Schluessen:

- Die Datei `C:\Users\frich\Documents\QuantowerExport\btc-closed.jsonl` waechst.
- Eine 1m-Zeile zeigt denselben Vertrag wie der Chart. Beim alten RJBO sind das S1-Score und Zone Active. Bei RJBO2 sind das Confidence, Diagnostic Score, Phase Active und Breakout Score. Decision, Boundary und EvidenceQuality muessen mit dem RJBO2-Fenster uebereinstimmen, sobald die Linien 7 bis 11 da sind.
- Eine 5m-Zeile zeigt dieselbe Setup- oder Countdown-Zahl wie der Trend-Counter-Chart.
- Eine 30m-Zeile zeigt dieselbe gewaehlte Lesart und denselben Invalidierungspreis wie der Elliott-Chart.
- Es wurde keine Order gesendet.

## Danach

Erst wenn diese Zeilen mit den Charts uebereinstimmen, beginnt die Strategieforschung. Trading Bot liest die Datei. Er liest die Indikatoren nicht von aussen.
