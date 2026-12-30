# Plan: Exporter fuer geschlossene Indikatorstaende

Stand 27. Dezember 2026. Der Exporter sendet keine Orders. Welches Forschungsdokument gilt, steht in [STAND.md](STAND.md).

## Warum innerhalb von Quantower

Der Zugangstest auf ALTrading hat gezeigt: Quantower oeffnet keine lokale Schnittstelle. RJBO, TD Sequential und Elliott halten ihren Stand im Prozess. Der Exporter ist deshalb ein Quantower-Indikator. Er wird auf jeden der drei Charts gelegt.

## Charts auf ALTrading

| Chart | Indikator | Rolle im Exporter |
| --- | --- | --- |
| 1m | RJBO, Anzeigename `RJBO v5`, auch bei RJBO2 | aus dem 1m-Zeitraum |
| 5m | TD Sequential | aus dem 5m-Zeitraum |
| 30m | Elliott Wave | aus dem 30m-Zeitraum |

Symbol im Workspace: `BTCUSDT_SWAP` ueber Bybit V5.

## Wann eine Zeile entsteht

Ein Balken gilt als geschlossen, sobald der naechste Balken eroeffnet. Der neueste Balken bleibt der laufende Balken und geht nicht in den Stand ein.

Bei jedem solchen Schluss schreibt der Exporter eine Zeile nach `btc-closed.jsonl`. Die Zeile enthaelt den letzten geschlossenen Stand aller drei Indikatoren, nicht nur den des Charts, der gerade geschlossen hat.

Waehrend Quantower die Historie laedt, wird kein Live-Schluss geschrieben.

## Woher der Stand kommt

**RJBO, 1m.** Der Exporter sucht die schon laufende Instanz `RJBO v5` auf demselben Chart. Eine zweite RJBO-Instanz wird nicht gestartet, weil sie andere Einstellungen haette. Der Linienname entscheidet den Vertrag.

`RJBO v5` schreibt die Linien des geschlossenen Balkens erst in seinem eigenen `NewBar`. Liegt der Exporter in der Aufrufreihenfolge davor, waere ein sofortiges `GetValue` der vorige Balken. Deshalb haelt der 1m-Exporter Schluss, Trade-Anzahl, Kaufvolumen und Verkaufsvolumen beim Balkenschluss fest und schreibt die Zeile erst, wenn `_lastProcessedBarTime` (sonst `_lastLiveBarTime`) den geschlossenen Open traegt. Fehlt das Feld, wie beim alten RJBO, wartet er auf den naechsten Tick oder eine Zeichnung. Eine Zeile bleibt nicht liegen: spaetestens nach 40 solchen Versuchen oder beim naechsten 1m-Schluss wird sie geschrieben. Fehlt `RJBO v5` auf dem Chart, wird sofort mit dem bestehenden Fehlgrund geschrieben. Die Reihenfolge der Indikatoren auf dem Chart spielt keine Rolle.

Alter RJBO, `contract` `rjbo-v5`: Linie 0 `S1 Score`, Linie 1 `S2 Score`, Linie 5 `Zone Active`. Geschrieben werden `s1Score`, `s2Score` und `zoneActive`.

RJBO2, `contract` `rjbo2`: Linie 0 `Decision Confidence`, Linie 1 `Diagnostic Score`, Linie 5 `Phase Active`, Linie 6 `Breakout Score`. Geschrieben werden `confidence`, `diagnosticScore`, `phaseActive` und `breakoutScore`. `s1Score`, `s2Score` und `zoneActive` bleiben leer.

RJBO2 veroeffentlicht Decision, Phase, Boundary, Marker und EvidenceQuality auf den Linien 7 bis 11 mit den Namen `Decision`, `Phase`, `Boundary`, `Decision Marker` und `Evidence Quality`. Die Codes stehen in [RJBO2-PLAN.md](RJBO2-PLAN.md), Abschnitt 7.1. Fehlen diese Linien oder tragen sie keinen erlaubten Code, bleibt `contract` auf `rjbo2`, `contractReady` ist falsch, und die Zeile ist nicht `complete`.

Sind die Liniennamen unbekannt, bleibt `contract` leer und die Zeile ist nicht `complete`.

Orderflow misst der Exporter selbst ueber `Symbol.NewLast`: Trade-Anzahl, Kaufvolumen, Verkaufsvolumen, Delta. Ohne Trade auf dem geschlossenen Balken ist die Zeile unvollstaendig.

**Trend Counter, 5m.** TD Sequential legt den Stand nicht auf eine lesbare Linie. Der Exporter rechnet die geschlossenen 5m-Balken mit derselben Engine nach, Kopie von SPEC-1.0. Der laufende Balken bleibt draussen. Ausgegeben werden Setup, Countdown, Recycle und die aktiven TDST-Linien. Die Risk-Linie bleibt gesetzt, solange der geschlossene Balken zwischen ihrem Start und `EndBar` liegt. `riskPrice` und `riskDirection` sind die zuletzt begonnene aktive Risk-Linie. `activeRiskBuy` und `activeRiskSell` bleiben getrennt, falls beide Seiten noch aktiv sind.

**Elliott, 30m.** Der Chart veroeffentlicht das `CountSet` in `SharedCounts`, aber erst beim Zeichnen. Der Exporter ruft `CountSet.Shown` auf, dieselbe Vorrangkette wie Chart, Panel und Screener: ausgewaehltes Szenario, sonst Hold, sonst ausgewaehlter Vorschlag. Er rechnet Hold, Szenario und die Phasen-Tabelle nicht nach. `source` kommt nur aus `HoldLabel.Name`. Fehlt `Shown`, bleibt `Choose` (alte DLL), und `elliott.contract` wird nicht auf `shown-v1` gesetzt.

Nach einem 30m-Schluss wartet der Exporter auf weitere Zeichnungen, bis der Stand da ist. Findet der genaue Symbol- und Periodenschluessel nichts, nimmt er den veroeffentlichten 30m-Stand desselben Symbols.

`family`, `direction`, `degree`, `phase`, `status`, `invalidationPrice` und `invalidationRule` sind ab `shown-v1` der Shown-Count. `reading` bleibt der Vorschlags-Schluessel (`LatticeId` oder Slot), nicht `Held.Id`. `source` ist `proposal`, `held` oder `scenario`. `holdLabel` ist der Text von `HoldLabel.Name` (`Proposal`, `Held`, `Held, needs review`, `Held, complete`, `Scenario`). `frozen` steht nur, wenn es wahr ist (Hold needs review, oder ungeloestes Szenario); `Held, complete` ist nicht frozen. `holdNeedsReview` und `scenarioHeld` stehen nur, wenn sie wahr sind (`bool?`, nie `"frozen":false`). `heldSince` ist ISO-8601 UTC aus `Held.HoldTimeUtc`. `scenarioId` bleibt leer, bis EW `SelectedScenarioId` veroeffentlicht.

## Frische

Ein Stand ist veraltet, wenn seit dem Open seines geschlossenen Balkens mehr als zwei Perioden dieses Indikators vergangen sind. Elliott auf 30m wird also nicht an der 1m-Uhr gemessen.

Eine Zeile ist `complete`, wenn RJBO gefunden wurde, `rjbo.contractReady` wahr ist, Orderflow da ist, Elliott veroeffentlicht ist und kein Stand veraltet ist. Beim alten RJBO ist der Vertrag vollstaendig, sobald die drei alten Linien gelesen sind. Bei RJBO2 ist er erst vollstaendig, wenn die Linien 7 bis 11 erlaubte Codes tragen. `complete` verlangt nicht `elliott.contract` und nicht `elliott.source`. Chart-Paritaet fuer Elliott gilt nur bei `elliott.contract` gleich `shown-v1` und gesetztem `source`.

## Was der Exporter nicht tut

- Keine Order, kein Hebel, kein Zugriff auf das AI-Subaccount.
- Kein Ersatz aus CSV, Alert, Screenshot oder blossem Kurs.
- Keine Strategieregel.

## Einbau auf ALTrading

1. Der Quantower-Ordner wechselt. Am 27. Dezember 2026 lief ALTrading auf `v1.147.18`. `v1.147.17` war danach nicht mehr der Installationsordner.
2. Der Build sucht `TradingPlatform.BusinessLayer.dll` unter `C:\Quantower\TradingPlatform\*\bin` (`QuantowerSearchRoot`, Default `C:\Quantower\TradingPlatform`). Liegen mehrere Versionsordner mit dieser Datei, nimmt er den mit der hoechsten Version (`vMAJOR.MINOR.PATCH`, etwa `v1.147.18` vor `v1.147.14`). `-p:QuantowerDll`, `-p:QuantowerBin` oder die Umgebung `QUANTOWER_BIN` haben Vorrang, wenn ein bestimmter Ordner gebraucht wird. Der Versionsordner der laufenden Installation enthaelt die Datei oft nicht; TD Sequential nutzte `v1.147.14`:

```powershell
Get-ChildItem -Path C:\Quantower -Recurse -Filter TradingPlatform.BusinessLayer.dll
dotnet build src\Exporter.Quantower\Exporter.Quantower.csproj -c Release
# optional, nur wenn nicht die neueste gefundene Version verwendet werden soll:
# dotnet build src\Exporter.Quantower\Exporter.Quantower.csproj -c Release -p:QuantowerBin="C:\Quantower\TradingPlatform\v1.147.14\bin"
```

3. Quantower **vollstaendig beenden**, bevor eine DLL kopiert wird. Nicht nur die Charts schliessen.
4. `Exporter.Quantower.dll` aus `src\Exporter.Quantower\bin\Release\net10.0-windows\` muss deutlich groesser als 4 KB sein. Dann `Exporter.Quantower.dll`, `Exporter.Core.dll` und `TDSequential.Engine.dll` nach `C:\Quantower\Settings\Scripts\Indicators\` kopieren. Liegt eine aeltere `Exporter.Core.dll` im `bin`-Ordner der laufenden Quantower-Version, dieselbe neue Datei auch dorthin kopieren. `ElliottWave.Core.dll` nicht ersetzen. Im Indikator-Dialog nach `BTC Closed Exporter` suchen, nicht unter Custom Scripts.
5. Quantower neu starten. Uhr notieren: Quantower zu, Copy fertig, Quantower wieder oben. Das ist `T_exporter` in [STAND.md](STAND.md), UTC und Wien. Den API-Pfad neu suchen. Am 27. Dezember 2026 war der Ordner `v1.147.18`. Beim E1-Deploy am 30. Dezember 2026: `T_exporter` = `2026-12-30T15:39:51Z` (16:39:51 CET), Start von Quantower mit Exporter `16f71ea`. Fenster C: erste 1m-Zeile Bar-Open >= `2026-12-30T15:42:00Z` (Lücke Bar-Open 15:39–15:41 UTC, 3 Bars); erste `complete:true` shown-v1-Zeile Bar-Open 15:44 UTC.
6. Auf den 1m-Chart `BTC Closed Exporter` legen. Der 1m-Zeitraum liest RJBO.
7. Auf den 5m-Chart denselben Indikator legen. Der 5m-Zeitraum rechnet Trend Counter.
8. Auf den 30m-Chart denselben Indikator legen. Der 30m-Zeitraum liest Elliott.
Die Rolle-Einstellung darf falsch stehen. Der Chartzeitraum entscheidet, damit ein 5m-Schluss RJBO nicht ueberschreibt und ein 30m-Schluss Elliott nicht auslaesst.
9. Ausgabeordner bleibt `C:\Users\frich\Documents\QuantowerExport`.

## Abnahme

Nach den ersten Live-Schluessen:

- Die Datei `C:\Users\frich\Documents\QuantowerExport\btc-closed.jsonl` waechst.
- Eine 1m-Zeile zeigt denselben Vertrag wie der Chart derselben geschlossenen Bar. Beim alten RJBO sind das S1-Score und Zone Active. Bei RJBO2 sind das Confidence, Diagnostic Score, Phase Active, Breakout Score, Decision, Phase, Boundary und EvidenceQuality.
- Eine 5m-Zeile zeigt dieselbe Setup- oder Countdown-Zahl wie der Trend-Counter-Chart.
- Eine 30m-Zeile zeigt dieselbe Shown-Lesart und denselben Invalidierungspreis wie der Elliott-Chart. `source` unterscheidet Hold von Vorschlag. `reading` ist der Vorschlags-Schluessel.
- Es wurde keine Order gesendet.

## Danach

Erst wenn diese Zeilen mit den Charts uebereinstimmen, beginnt die Forschung. Ein Leser nimmt `btc-closed.jsonl` und [STAND.md](STAND.md). Er liest die Indikatoren nicht von aussen und sendet keine Order. Alte Zeilen mit `s1Score` und RJBO2-Zeilen bleiben getrennt.
