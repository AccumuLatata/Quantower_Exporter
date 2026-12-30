# Stand der BTCUSDT-Forschung

Stand 27. Dezember 2026, 13:57 Wien. Das ist Forschung. Keine Order, kein Hebel, kein Zugriff auf das AI-Subaccount.

Dieses Blatt sagt, welches Dokument gilt. Die anderen Dokumente bleiben die Quelle für ihren eigenen Teil. Wo ein älterer Satz diesem Blatt widerspricht, gilt dieses Blatt.

## Was gilt

| Dokument | Gilt für |
|---|---|
| `docs/STAND.md` | aktueller Stand, Lesereihenfolge, was noch fehlt |
| `docs/EXPORTER.md` | wie eine Zeile in `btc-closed.jsonl` entsteht |
| `docs/HYPOTHESEN.md` | eingefrorene Lesart der alten RJBO-Stichprobe mit `s1Score` und `zoneActive` |
| `docs/RJBO2-PLAN.md` | Abgleich mit RJBO2. Abschnitt 8 ist ein Vorschlag und noch nicht eingefroren |
| `docs/ELLIOTT_SHOWN_PLAN.md` | Shown-Vertrag für Elliott. `Hub.complete` bleibt; Chart-Parität über `elliott.contract` |

`docs/HYPOTHESEN.md` wird nicht auf RJBO2 umgeschrieben. Die alte Stichprobe bleibt geschlossen.

## Charts

| Chart | Indikator | Rolle |
|---|---|---|
| 1m | RJBO. Der Anzeigename ist weiter `RJBO v5`, auch bei RJBO2 | Zeitpunkt |
| 5m | TD Sequential, Trend Counter | Rahmen oder Zeitpunkt, je Hypothese |
| 30m | Elliott Wave | Verbot, Richtung oder Rahmen, je Hypothese |

Symbol: `BTCUSDT_SWAP` über Bybit V5. Gelesen wird nur `btc-closed.jsonl`. Die Entscheidungsuhr ist die geschlossene 1m-Zeile.

Auf ALTrading lief Quantower am 27. Dezember 2026 in `v1.147.18`. `v1.147.17` war nach dem Morgenstart nicht mehr der Installationsordner. Beim nächsten Build den API-Pfad neu suchen.

## Eingebauter Stand

Diese Merges sind auf GitHub geprüft.

| Repo | Stand | Inhalt |
|---|---|---|
| `AccumuLatata/RJBO2` | `b261c8f`, PR #26 | Linien 7 bis 11: Decision, Phase, Boundary, Decision Marker, Evidence Quality |
| `AccumuLatata/RJBO2` | `0ef087a`, PR #27 | Docht durch VAL oder VAH zählt als Approach. `btcM1.ToleranceTicks` bleibt 20 |
| `AccumuLatata/RJBO2` | `944d1b3`, PR #28 | Live-Kalibrierung wird nach einem gelabelten Live-Event und nach dem Live-Session-Decay gespeichert |
| `AccumuLatata/Quantower_Exporter` | `ed06dc1`, PR #1 | 1m-Zeile wartet, bis RJBO die geschlossene Bar verarbeitet hat |
| `AccumuLatata/Quantower_Exporter` | `16f71ea`, PR #3 | Elliott Shown: `contract=shown-v1`, `source` proposal, held oder scenario |
| `AccumuLatata/EW` | `f70cffc`, PR #113 | W1: `SelectedScenarioId` am Shown, Panel und Narrative nutzen `Shown` |
| `AccumuLatata/EW` | `c3b19ef`, PR #112 | `Clear` → `ClearAction`, CS0108 |
| `AccumuLatata/EW` | `d0d507b`, PR #115 | Perf-Tests außerhalb der CI |
| `AccumuLatata/Quantower_Exporter` | `d6482b6`, PR #5 | Quantower-API-Pfadsuche im csproj, nur Build |

`AccumuLatata/RJBO` `main` steht am 27. Dezember 2026 auf `678e541`, nicht mehr auf `2113a0e`. Die RJBO2-Arbeit hat dieses Repo nicht als Forschungsquelle ersetzt.

## Live-Deploy 30. Dezember 2026

Am 30. Dezember 2026 wurde `AccumuLatata/RJBO2` `main` `051e17ce311595c4c778a323b5e35ab587f076d4` auf ALTrading deployt. Inhalt: PR #29 F22 Book-Span-Messung, nur Messung, Scoring bitgleich; PR #30 `AuditLogger.Flush` bei `OnClear`, Append statt Overwrite.

Quantower gestoppt 09:25:43.847 CET (08:25:43.847 UTC). `RJBO.Indicator.dll` kopiert 09:26:12.547 CET. Quantower gestartet 09:26:17 CET (08:26:17 UTC). RJBO2-Init 09:26:28 CET.

`RJBO.Indicator.dll` alt 160256 B, SHA256 `20E6C090DFA5633D0E9851DDA9769E511458364F039F82E1E31EDAEEE09F4746` (Stand `944d1b3`). Neu 171008 B, SHA256 `05E23FC39BF0B44661877B5FC0DDFA5253F781E6108157B09C67BCA3AA8A68EB`.

`btc-closed.jsonl`: letzte Zeile der alten DLL geschrieben 09:25:01.141 CET (Bar-Open 09:24 CET). Erste Zeile der neuen DLL 09:30:00.412 CET (Bar-Open 09:29 CET). Erste neue 1m `complete:true` 09:31:00.400 CET (Bar-Open 09:30 CET). Fehlende 1m-Bars: Bar-Open 09:25-09:28 CET (4 Bars, Neustartlücke). Trennregel für Auswertungen: Zeilen mit Bar-Open >= 30.12.2026 08:29 UTC stammen von `051e17c`, davor von `944d1b3`.

Snapshots: ab 30.12.2026 neue Dateien `RJBO_Snapshots_<SYM>_M1_2026-12-30_schema2.csv` mit 222 Spalten (195 alt + Book-Span/F22 + Full*). Erste Live-Zeilen: MNQH7 09:29:00 CET, MESH7 09:29:00 CET, BTC/USDT 09:37:00 CET. Beim Laden geschriebene Historienzeilen haben leere Messspalten.

Kalibrierung vorher/nachher je `NEff` 50, Confidence 0.8333 (BTC, MNQH7, MESH7), nicht zurückgesetzt.

Auf ALTrading steht das Deploy-Protokoll unter `C:\Users\frich\AppData\Local\RJBO2\DEPLOY_LOG.md`.

Nächster Schritt laut Plan: Phase 2 Messung (mindestens 2 volle Sessions plus erste normale Januarwoche, strikt je Symbol und Phase). Keine Verhaltensänderung an #22 vor Florians Entscheidung.

## Exporter-Deploy E1, 30. Dezember 2026

Exporter E1 `16f71ea` (PR #3) deployed 30.12.2026. EW-DLLs unverändert (Hold-Build vom 29.12.). W1 (EW #113) NICHT deployed; `scenarioId` und `heldSince` fehlen, bis W1 live ist (Stand 16:39 CET; W1 seit T_ew live, siehe unten).

`T_exporter` = `2026-12-30T15:39:51Z` (16:39:51 CET), Start von Quantower mit Exporter `16f71ea`. Fenster C beginnt damit bei der ersten 1m-Zeile mit Bar-Open >= `2026-12-30T15:42:00Z` (erste neue Zeile; Lücke Bar-Open 15:39–15:41 UTC, 3 Bars). Erste `complete:true` shown-v1-Zeile: Bar-Open 15:44 UTC.

Hashes (SHA256):

| Datei | SHA256 |
|---|---|
| `Exporter.Quantower.dll` | `B53A8B62AD89B99F935AF98F326E2F4B72587C0A9FA9ECFAA86AB0B45E3C6F22` |
| `Exporter.Core.dll` | `2859D35DDB21229EE987E73DA889D0B808D87675172A06E92F4322F8A74E17E5` |
| `TDSequential.Engine.dll` | `47E61AB74E19E1EC8012FBED6266D901950D36A3D5CB7D9A7256733CC11553A6` |

Vollprotokoll: `C:\Users\frich\AppData\Local\RJBO2\DEPLOY_LOG.md` auf ALTrading.

## EW-Deploy W1, 30. Dezember 2026

EW `f70cffc` deployed 30.12.2026. `T_ew` = `2026-12-30T16:26:27Z` (17:26:27 CET), Start von Quantower mit den neuen EW-DLLs.

Lücke Bar-Open 16:26–16:28 UTC (3 Bars). Erste neue Zeile Bar-Open 16:29 UTC. Erste `complete:true` Bar-Open 16:30 UTC.

Ab `T_ew` können `scenarioId` und `heldSince` in shown-v1-Zeilen erscheinen (nur bei aktivem Hold oder Szenario). Bis zum Deploy-Zeitpunkt waren alle Zeilen `source=proposal`. Exporter und RJBO unverändert.

Hashes (SHA256):

| Datei | SHA256 |
|---|---|
| `ElliottWave.Core.dll` | `E5E4001851B882292F643A6C42F99052716ED8D02B8EF16CBFBB54BD719C4B20` |
| `ElliottWave.Quantower.dll` | `0A109847131F218B6A10B3E6A50F1BA0F26A4F4C7D7495E7E209867ECD96FC20` |
| `ElliottWave.Quantower.Panel.dll` | `1F3E6A1B5012CDB9A80DA8A3DB6D82946F7771A3483B6ED995DD0B47ABE6C3B3` |

Vollprotokoll: `C:\Users\frich\AppData\Local\RJBO2\DEPLOY_LOG.md` auf ALTrading.

## Elliott-Shown, drei Fenster

`complete` für RJBO2 bleibt wie bisher: RJBO gefunden, `contractReady`, Orderflow, Elliott veröffentlicht, kein Stand veraltet. Geschriebenes `complete: true` nicht neu berechnen.

Elliott-Felder als Chart-Parität (Shown, Hold, Szenario) nur lesen, wenn `elliott.contract` gleich `shown-v1` ist und `elliott.source` einer von `proposal`, `held`, `scenario` ist. Fehlt das, sind die Elliott-Felder kein Beleg für den Chart.

Der Cutoff `2026-12-30T08:26:00Z` (30.12.2026, 09:26 CET) ist die gemeldete Betriebszeit des EW-DLL-Tauschs auf ALTrading, kein Git-SHA. EW `293c3f4` ist der 28.12. `T_exporter` = `2026-12-30T15:39:51Z` (16:39:51 CET), Start von Quantower mit Exporter `16f71ea`.

Fenster C beginnt damit bei der ersten 1m-Zeile mit Bar-Open >= `2026-12-30T15:42:00Z` (erste neue Zeile; Lücke Bar-Open 15:39–15:41 UTC, 3 Bars). Erste `complete:true` shown-v1-Zeile: Bar-Open 15:44 UTC.

| Fenster | Zeit | Zählen |
|---|---|---|
| A | `writtenUtc < 2026-12-30T08:26:00Z` | Elliott ist Vorschlag (alte EW-DLL, Build 24.12.). Alte RJBO-Stichprobe bleibt `HYPOTHESEN.md` |
| B | `08:26:00Z ≤ writtenUtc < 2026-12-30T15:39:51Z` | EW Hold-fähig, Exporter noch Choose. Nicht als Shown-Stichprobe. RJBO2 weiter über das geschriebene `complete: true` |
| C | `writtenUtc ≥ 2026-12-30T15:39:51Z` und `elliott.contract == shown-v1` | einzige Stichprobe für Hold, Szenario und Chart-Parität |

Die drei Fenster nicht mischen. Fenster B nicht als Shown lesen. Fenster C bleibt ab `T_exporter`; Zeilen ab `T_ew` tragen zusätzlich die W1-Szenario-Id.

## Welcher RJBO-Vertrag in der Zeile steht

Der Exporter erkennt den Vertrag am Liniennamen.

| `rjbo.contract` | Bedeutung | Zählen |
|---|---|---|
| `rjbo-v5` | alter RJBO. Felder `s1Score`, `s2Score`, `zoneActive` | nur mit `docs/HYPOTHESEN.md`, und nur die alte Stichprobe |
| `rjbo2` | RJBO2. Felder `confidence`, `diagnosticScore`, `phaseActive`, `breakoutScore`, `decision`, `phase`, `boundary`, `decisionMarker`, `evidenceQuality` | nur `complete: true`, `trigger` `1m`, ab dem sauberen Start |
| fehlt | Liniennamen unbekannt | nicht zählen |

Bei RJBO2 bleiben `s1Score`, `s2Score` und `zoneActive` leer. Confidence ist kein alter Score.

RJBO2 veröffentlicht die Linien 7 bis 11. Eine RJBO2-Zeile ist `complete`, wenn diese Codes gelesen sind, Orderflow da ist, Elliott veröffentlicht ist und kein Stand veraltet ist. `complete` verlangt nicht `elliott.contract` und nicht `elliott.source`.

Der 1m-Exporter liest RJBO erst, wenn `_lastProcessedBarTime` oder `_lastLiveBarTime` den geschlossenen Open trägt. Zeilen vor dem sauberen Start können den RJBO-Stand der vorigen Bar tragen.

Alte Zeilen mit `s1Score` und neue Zeilen mit `contract: rjbo2` werden nicht gemischt. RJBO2-Zeilen vor `2026-12-26T22:09:00Z` gehören nicht in die saubere Stichprobe.

## Saubere Stichprobe

Start: `2026-12-26T22:09:00Z`, 26. Dezember 2026, 23:09 Wien. Das ist der gemeldete Start nach dem 1-Bar-Fix. Die Parität einer Bar um 23:10 Wien zwischen RJBO-Snapshot und JSONL ist ein Live-Bericht von ALTrading, hier nicht neu ausgezählt.

Gemeldeter Stand am 27. Dezember 2026, 13:57 Wien, nur `complete: true`, `trigger` `1m`, `contract` `rjbo2`, ab dem Start:

- 371 Zeilen, 0 Duplikate, 0 `rjboStale`
- Lücken: 01:11 bis 09:30 Wien, und 11:05 bis 11:07 Wien
- Phase: Idle 202, Run 109, Probe 23, Approach 21, Break 16
- Decision: None 202, Unresolved 136, Breakout 30, Rotation 3
- EvidenceQuality: Full 221, Partial 150

Diese Verteilung ist noch keine Hypothesenzählung. Rotation ist selten. Unresolved und Partial sind häufig. Abschnitt 8 bleibt deshalb uneingefroren.

Der Offline-Audit vom 27. Dezember 2026, 09:33 Wien, ist ebenfalls ein Bericht: RawScore und DecisionEngine ohne Abweichung, Drift Normal. Feature #12 fehlte auf 95,2 Prozent der Live-Zeilen, Feature #22 auf 89,0 Prozent. Das erklärt einen Teil von Partial und Unresolved. Die Regeln werden deswegen nicht gelockert.

Test C um 01:00 Wien am 27. Dezember: SessionKey wechselte, die JSONL-Zeilen danach waren `complete: true`. Der direkte Nachweis, dass `EventWeights` beim nächsten Wechsel mit 0,7 gedämpft und gespeichert werden, steht noch aus. `NEff` ist die ungewichtete Event-Zahl.

Am 27. Dezember, 13:53 Wien, meldete die Kalibrierungsdatei `NEff` 7 nach dem Laufzeit-Speichern aus PR #28.

## Was noch fehlt

1. Die Stichprobe weiterlaufen lassen. Mehrere Tage mit Europa- und US-Session. Die bisherige Verteilung reicht nicht zum Einfrieren.
2. Am 28. Dezember 2026, 01:00 Wien, in der Kalibrierungsdatei prüfen, dass `EventWeights` mit 0,7 gedämpft und gespeichert sind.
3. Danach die Leseregeln aus Abschnitt 8 von `docs/RJBO2-PLAN.md` einfrieren, als neues Dokument, und erst dann zählen.
4. Test A auf MNQ oder MES nach dem Jahreswechsel, wenn die Futures wieder laufen.

Die RJBO2-README und der User Guide beschreiben die untere Kante noch mit dem Stand vor dem Fix vom 26. Dezember 2026. Für die Forschung gilt der Code: hoher BreakoutScore heißt Breakout, tiefer BreakoutScore heißt Rotation, an beiden Kanten.

## Was ein Leser nicht tun darf

- Keine Order, kein Hebel, kein Zugriff auf das AI-Subaccount.
- Keine Regel aus `s1Score` auf eine RJBO2-Zeile anwenden.
- RJBO2-Zeilen vor `2026-12-26T22:09:00Z` nicht in die saubere Stichprobe nehmen.
- Abschnitt 8 von `docs/RJBO2-PLAN.md` nicht als eingefrorene Regel lesen.
- Die Elliott-Fenster A, B und C nicht mischen. Fenster B nicht als Shown lesen.
- Elliott-Felder ohne `elliott.contract == shown-v1` nicht als Chart-Parität lesen.
- Keine Schwelle ändern, weil diese kurze Stichprobe so aussieht.
- Die gemeldeten 371 Zeilen nicht als Beleg für H1 bis H4 lesen.
