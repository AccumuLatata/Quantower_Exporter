# Plan: Exporter schreibt denselben Elliott-Stand wie der Chart (Shown)

PLANUNG. Kein Code, kein PR, kein Commit, kein Merge.

Quellen: Quantower_Exporter `main`; EW `main` `293c3f4` (Commit **28.** Dezember 2026, 23:52 CET, Merge #111). `docs/STAND.md` gilt vor älteren Sätzen. Keine Order, kein Hebel, kein AI-Subaccount. `AccumuLatata/RJBO` und der RJBO2-Linienvertrag (Linie 11 `Evidence Quality` usw.) bleiben unverändert.

---

## 1. Urteil

Der Exporter verletzt die Abnahme in `docs/EXPORTER.md`: eine 30m-Zeile muss dieselbe gewählte Lesart und denselben Invalidierungspreis zeigen wie der Elliott-Chart. Heute liest `ElliottSharedReader` nur den Vorschlag (`Choose` über `LatticeId` / `Slot` / `Primary`). Chart, Panel und Screener nehmen die Shown-Kette: ausgewähltes Szenario, sonst Hold, sonst ausgewählter Vorschlag.

Der Kanal `SharedCounts.Publish` legt bereits das ganze `CountSet` ab, inklusive `Held`, `HeldPattern`, `ScenarioPattern`, `ScenarioHeld`, `Scenarios`, `HoldNeedsReview`. Die Shown-Lesart muss der Exporter nicht neu berechnen. Er muss `CountSet.Shown` aufrufen statt `Choose`.

Ein zweites, vom Chart unabhängiges Shown im Exporter ist verboten. Quelle der Wahrheit bleibt `CountSet.Shown` in EW.

`complete` prüft diese Parität heute nicht. Nach der Änderung bleibt `Hub.complete` die Zeilen-Vollständigkeit (RJBO, Orderflow, Trend, Elliott veröffentlicht, nicht veraltet). Die Shown-Parität steht in `elliott.contract` / `elliott.source` und ist der Zählfilter für Elliott, nicht die RJBO2-Vollständigkeit. Begründung in Abschnitt 5.

---

## 2. Was der Chart wirklich zeigt

Vorrang, eine Zeile in `CountSet.Shown`:

```text
Shown(choice) = ScenarioPattern ?? (Held is not null ? HeldPattern : Choose(choice))
```

Das nutzen:

| Oberfläche | Aufruf |
|---|---|
| Chart | `AnalysisCache.Scene` → `Counts.Shown(ShownChoice())` |
| Screener | `Screener.FromPublished` → `Counts.Shown(choice)` |
| Live-Panel | `ElliottWaveRenderer` → `SharedCounts.Read` → `PanelChecklist.Rows`; dort dieselbe Ternary **inlined**, nicht der Methodenaufruf `Shown` |
| Narrative | `CountNarrative.SentencesFor` — ebenfalls inlined |

`HoldLabel.Name` beschriftet den Stand:

| Bedingung | Label |
|---|---|
| `ScenarioPattern != null` und nicht `ScenarioHeld` | `Scenario` |
| `Held == null` | `Proposal` |
| `HoldNeedsReview` | `Held, needs review` |
| Held vollständig, bestätigt, Ende nicht developing | `Held, complete` |
| sonst bei Hold | `Held` |

Wenn das ausgewählte Szenario selbst gehalten ist (`ScenarioHeld`), zeigt `Shown` das Live-`HeldPattern`. `HoldLabel` sagt dann Held, nicht Scenario. Der Export folgt dieser Beschriftung: `source=held`, plus `scenarioId` und `scenarioHeld=true`, sobald die Id veröffentlicht ist.

Hold endet, sobald High/Low die gehaltene Invalidierung berührt (`HeldInvalidation`, Phasen-Tabelle in `LiveRules`, HOLD-4). Danach ist `Held` leer und `Shown` fällt auf den Vorschlag zurück. Ein stilles Halten des Alternate ist verboten (Test `Touched_invalidation_releases_the_hold`).

Ungelöstes Szenario bleibt auf den gespeicherten Pivots eingefroren (HOLD-9). Hold mit `HoldNeedsReview` bleibt auf den letzten gültigen Pivots (HOLD-5). Chart-ATR ändert den Hold nicht (HOLD-13). `Held, complete` darf das letzte Extrem noch verschieben (HOLD-6) und gilt nicht als `frozen`.

`CountShare.ForPanel` ignoriert `ScenarioPattern` (Hold oder Choose). Aufrufer sind nur Tests, nicht das Live-Panel. Das ist Hygiene, kein Panel-Fix.

Drift-Stelle in EW: Panel und Narrative kopieren die Ternary. Ändert sich `Shown` ohne diese Stellen, driftet die UI. Deshalb der schmale EW-PR (Abschnitt 7).

---

## 3. Was der Exporter heute tut

`ElliottSharedReader.Read` (Quantower, Reflection auf `ElliottWave.Core`):

1. `SharedCounts.Read(symbol, period)`, sonst `PublishedCounts` mit Symbol/30m-Fallback.
2. `pattern = Choose(counts, latticeId, slot)` — **nie** `Shown`, **nie** `HeldPattern` / `ScenarioPattern`.
3. Schreibt `family`, `direction`, `degree`, `phase`, `status`, `invalidationPrice`, `invalidationRule`, `reading` (= LatticeId oder Slot), `version`.

`complete` in `SnapshotHub`: RJBO gefunden, `contractReady`, Orderflow, Trend vorhanden, `elliott.Published`, kein Stand veraltet. Es prüft nicht, ob die Lesart Shown ist. Deshalb bleibt `complete: true`, während Chart und JSONL auseinanderlaufen, sobald ein Hold oder Szenario aktiv ist.

`JsonlWriter` serialisiert `CombinedRow` mit camelCase, ohne `DefaultIgnoreCondition`. Neue Properties an `ElliottSlice` erscheinen sonst in jeder Zeile (`"source":null`, `"frozen":false`). Global `WhenWritingNull` ist verboten: es würde bestehende Null-Felder weglassen und das alte JSON ändern.

`ElliottSharedReader` liegt in `Exporter.Quantower` und fällt ohne Quantower-API aus dem Compile. Unit-Tests laufen nur gegen `Exporter.Core`. Die Shown-Auflösung muss nach `Exporter.Core`; der Reflection-Adapter bleibt dünn in Quantower. Keine Projekt-Referenz auf `ElliottWave.Core`.

---

## 4. Muss EW etwas Neues veröffentlichen?

**Shown-Pattern: nein.** `SharedCounts.Publish` schreibt schon `cache.Counts`. `CountSet.Shown` und `HoldLabel.Name` existieren auf `293c3f4` und auf der Hold-fähigen DLL vom 29.12. Der Exporter ruft `Shown` per Reflection. Kernparität (Familie, Richtung, Grad, Phase, Status, Invalidierung, `source`) braucht keine neue EW-DLL.

**Szenario-Id: ja, nur dafür ein schmaler EW-PR.** `selectedScenarioId` lebt nur in `AnalysisCache`. Die Szenario-Liste hat `Id` / `Held` / `Invalidated`, kein Selected. Die Id aus der Liste zu raten wäre Heuristik und ist verboten. Ohne diesen PR bleibt `elliott.scenarioId` leer.

**`ShownSource()`: nein.** Das wäre dieselbe Groblogik wie `HoldLabel.Name`. Der Exporter mappt `HoldLabel.Name` auf `proposal|held|scenario`. Kein dritter Pfad.

PR #112 (`Clear` → `ClearAction`) ändert den Kanal nicht. Es ist ein Quantower-Build-Fix (CS0108, `Indicator.Clear()`). Unabhängig mergen, **vor** dem nächsten Quantower-Rebuild der EW-Indikator-DLL. Nicht mit dem Shown-PR mischen. Für Core-only W1 nicht nötig.

---

## 5. Datenvertrag (additiv)

Bestehende `elliott.*` Namen bleiben. Bedeutung von `family` / `direction` / `degree` / `phase` / `status` / `invalidationPrice` / `invalidationRule` ab `shown-v1`: der **Shown**-Count, nicht der Vorschlag.

`reading` bleibt die Vorschlags-Wahl (`LatticeId` oder Slot), also `ShownChoice()` / der Dropdown-Schlüssel, nicht `Held.Id`. Nach dem Fix können `family` und `invalidationPrice` vom Hold kommen, während `reading` weiter Primary/Lattice ist. H1/H2/H4 dürfen `reading` nicht als Shown-Identität lesen.

Neue Felder unter `elliott`. Strings mit `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`. Die drei Flags als `bool?` mit demselben Ignore — **nicht** als `bool`, weil `WhenWritingNull` `false` nicht weglässt.

| Feld | Werte | Wann schreiben |
|---|---|---|
| `contract` | `shown-v1` | nur wenn `CountSet.Shown` wirklich aufgerufen wurde |
| `source` | `proposal` \| `held` \| `scenario` | nur zusammen mit `shown-v1` |
| `holdLabel` | `Proposal` \| `Held` \| `Held, needs review` \| `Held, complete` \| `Scenario` | sobald `HoldLabel.Name` lieferbar |
| `frozen` | `true` | nur dann; sonst weglassen |
| `holdNeedsReview` | `true` | nur dann |
| `scenarioHeld` | `true` | nur dann |
| `scenarioId` | string | nur wenn EW `SelectedScenarioId` veröffentlicht hat |
| `heldSince` | ISO-8601 UTC aus `Held.HoldTimeUtc` | wenn `Held` gesetzt |

`source` aus `HoldLabel.Name` (ein Pfad):

- `Scenario` → `scenario`
- `Proposal` → `proposal`
- alles andere (`Held`, `Held, needs review`, `Held, complete`) → `held`

Fehlt der Typ `HoldLabel` (Fenster-A-DLL ohne Hold): kein `shown-v1`, kein `source`. Nicht aus Flags nachbauen, außer dieser DLL ohnehin nur Proposal kennt — dann gilt der Choose-Pfad ohne Vertrag.

`frozen = true` genau dann, wenn:

- `source=held` und `HoldNeedsReview`, oder
- `source=scenario` (ungelöstes Szenario steht auf gespeicherten Pivots)

`Held, complete` ist nicht `frozen`.

### Was `complete` nach der Änderung heißt

`Hub.complete` bleibt:

- RJBO gefunden, `contractReady`, Orderflow
- Trend vorhanden
- `elliott.Published`
- kein Stand veraltet

`Published` heißt nach E1: `Shown()` hat ein Pattern geliefert, **wenn** die Methode existiert. Existiert `Shown` nicht, bleibt Choose wie heute. `Hub.complete` verlangt **nicht** `shown-v1` und **nicht** `source`.

Grund: `complete: true` ist der Zählfilter der RJBO2-Stichprobe (`docs/STAND.md`, `RJBO2-PLAN.md` §7.2). Ein Umbau würde neue 1m-Zeilen verwerfen, sobald Elliott keinen Shown-Count hat (`Held != null && HeldPattern == null`, Hold needs review ohne restaurierbares Pattern), obwohl RJBO und Trend stehen. Alte Zeilen in der Datei behalten ihr geschriebenes `complete`; neu berechnen darf man sie nicht.

Elliott-Forschung (H1-Verbot, H2, H4, Chart-Parität) zählt nur Zeilen mit:

- `complete: true` (wie bisher)
- `elliott.contract == "shown-v1"`
- `elliott.source` in `{proposal, held, scenario}`

Fehlt der Shown-Count: `Published=false`, kein `shown-v1` nicht stempeln, Zeile nicht `complete`. Das entspricht „kein Count auf dem Chart“.

Proposal-only, kein Hold, kein Szenario, `Shown` delegiert an `Choose`: die alten Schlüssel `family` / `direction` / `degree` / `phase` / `status` / `invalidationPrice` / `invalidationRule` / `reading` sind bitgleich zur heutigen Choose-Ausgabe. Die ganze Zeile ist nicht byte-identisch, weil `contract` und `source` dazukommen. Der Regressionstest prüft die alten Schlüssel.

Alte Zeilen ohne `elliott.contract` bleiben lesbar. Sie gehören nicht in die Shown-Stichprobe.

---

## 6. Stichproben trennen

Drei Fenster, nicht zwei. Mischen ist verboten.

Der Cutoff `2026-12-30T08:26:00Z` (30.12.2026, 09:26 CET) ist eine **Betriebsangabe** (DLL-Tausch auf ALTrading), kein Git-Datum. In den Repos steht er nicht. `CountSet.Shown` liegt in Core seit `a845644` (27.12.2026). `293c3f4` ist der 28.12. „Build 24.12.“ / „Build 29.12.“ sind die gemeldeten ALTrading-Builds. CET-Umrechnung 08:26Z = 09:26 CET stimmt. Liegt der Hold-fähige Copy früher als 08:26Z, kann Fenster A bereits Choose≠Shown enthalten; das vor dem Einfrieren der Tabelle an der JSONL prüfen.

| Fenster | Zeit | EW | Exporter | Zählen |
|---|---|---|---|---|
| A | `writtenUtc < 2026-12-30T08:26:00Z` | alte DLL, Build 24.12., nur Vorschlag | Choose = Shown, weil kein Hold in der DLL | Elliott dort ist Vorschlag. Alte RJBO-Stichprobe bleibt `HYPOTHESEN.md` |
| B | `08:26:00Z ≤ writtenUtc < T_exporter` | EW Build 29.12., Hold fähig | noch Choose | **nicht** als Shown-Stichprobe. Liegt ein Hold oder Szenario, können Familie/Richtung/Invalidierung vom Chart abweichen. RJBO2 weiter über das **geschriebene** `complete: true` |
| C | `writtenUtc ≥ T_exporter` und `elliott.contract == shown-v1` | Hold-fähig | `Shown()` wirklich aufgerufen | einzige Stichprobe für Hold/Szenario/Shown |

`T_exporter` ist der notierte Zeitpunkt, zu dem Quantower nach dem Exporter-DLL-Copy wieder läuft. Fehlt `shown-v1`, zählt die Zeile nicht in C, auch nach `T_exporter`. Choose-Fallback darf `shown-v1` **nicht** setzen — sonst landet Vorschlags-JSON in C.

RJBO2-saubere Stichprobe ab `2026-12-26T22:09:00Z` bleibt. Elliott-Shown ist ein zweiter Schnitt in derselben Datei, über `elliott.contract`, nicht über ein umdefiniertes `complete`.

---

## 7. PRs

Minimal und drift-sicher: **ein Pflicht-PR (Exporter)** plus **ein schmaler EW-PR** für Szenario-Id und Shown-Aufruf an Panel/Narrative, plus **unabhängiges #112**.

Abhängigkeit: E1 darf gegen die Hold-fähige Core-DLL (`Shown` existiert). W1 ist nicht Voraussetzung für Chart-Parität. Soll `scenarioId` ab der ersten C-Zeile stehen, W1 **vor** `T_exporter` deployen. Sonst bleibt `scenarioId` in C leer, bis W1 liegt — das Feld ist optional, nicht Teil der C-Definition.

Nicht anfassen: `RjboContract` (Linie 11 bleibt `Evidence Quality`), `btc-closed.jsonl`-Semantik von RJBO/Trend, `AccumuLatata/RJBO`, Abschnitt 8 von `RJBO2-PLAN.md` (bleibt uneingefroren).

### PR-E1 — AccumuLatata/Quantower_Exporter (Pflicht)

Ziel: JSONL-Elliott ist die Shown-Lesart plus Modusfelder. Docs trennen die Fenster. `Hub.complete` unverändert außer: `Published` folgt `Shown()`, wenn die Methode da ist.

Dateien:

- Neu `src/Exporter.Core/ElliottShownResolver.cs` — Reflection: `Shown(string)` / `Shown(slot)`. Nur wenn `Shown` fehlt: `Choose` und **kein** `shown-v1`. `source` nur über `HoldLabel.Name` (Typ `ElliottWave.HoldLabel` in derselben Assembly wie `CountSet`), grob gemappt. Liest `SelectedScenarioId` falls vorhanden, `Held.HoldTimeUtc`, `HoldNeedsReview`, `ScenarioHeld`. Keine eigene Phasen-Tabelle, keine eigene Invalidierung, keine Flag-Ternary als dritter Source-Pfad.
- `src/Exporter.Quantower/ElliottSharedReader.cs` — nach dem SharedCount den Resolver statt privatem `Choose`. Pattern-Felder weiter per Reflection. `Published` nur wenn Shown-Pattern nicht null. `contract=shown-v1` nur nach echtem `Shown()`-Aufruf.
- `src/Exporter.Core/Snapshots.cs` — neue Properties an `ElliottSlice`; JsonIgnore WhenWritingNull auf allen neuen Feldern; Flags als `bool?`.
- `src/Exporter.Core/SnapshotHub.cs` — `complete`-Formel **nicht** um `shown-v1`/`source` erweitern. Optional eine reine Hilfsfunktion `ElliottContract.IsShownSample(slice)` für Tests und Docs, nicht für `Hub.Build`.
- `tests/Exporter.Core.Tests/` — Abschnitt 8.
- Docs: `docs/STAND.md`, `docs/EXPORTER.md`, `docs/HYPOTHESEN.md` (nur Trenn-Hinweis), `docs/RJBO2-PLAN.md` **§7.2** (nicht nur ein Satz hinten).

Rollback: vorige `Exporter.Quantower.dll` + `Exporter.Core.dll` bei geschlossenem Quantower zurückkopieren. `elliott.contract` verschwindet, Fenster C endet. JSONL nicht umschreiben.

### PR-W1 — AccumuLatata/EW (schmal, Core)

Ziel: Szenario-Id steht auf dem veröffentlichten `CountSet`. Panel und Narrative rufen `Shown`, damit die Ternary nicht driftet. Kein `ShownSource`. Kein Quantower-UI.

Dateien:

- `src/ElliottWave.Core/Counts/CountSet.cs` — `SelectedScenarioId` als **letzter** Record-Parameter mit Default `null` (kein Ctor-Bruch in der Mitte).
- `src/ElliottWave.Core/AnalysisCache.cs` — `AttachScenarios` setzt `SelectedScenarioId`.
- `src/ElliottWave.Core/PanelChecklist.cs` und `src/ElliottWave.Core/CountNarrative.cs` — inlined Ternary durch `counts.Shown(...)` ersetzen.
- `src/ElliottWave.Core/SharedCounts.cs` — `CountShare.ForPanel` auf `Shown` umstellen (Hygiene, Tests).
- Tests: Szenario gewählt / anderer Count gehalten → `SelectedScenarioId` gesetzt, `Shown` = ScenarioPattern; `ScenarioHeld` → `HoldLabel` Held, Shown = HeldPattern; ForPanel mit Szenario liefert ScenarioPattern; Proposal-Fixtures unverändert.

Rollback: Revert. Exporter ignoriert fehlendes `SelectedScenarioId` (`scenarioId` weggelassen).

### Nicht als PR in diesem Auftrag

- EW PR #112: unabhängig mergen, bevor die Quantower-EW-DLL neu gebaut wird.
- Kein PR in RJBO / RJBO2.
- Kein Merge in diesem Auftrag.

---

## 8. Tests (PR-E1)

Fakes mit echten Methoden `Shown` / `Choose` / und optional `HoldLabel` am Assembly-Typ, nicht eine zweite Chart-Logik im Produktionscode. Der Resolver **muss** `Shown` aufrufen. Ein Fake, dessen `Shown` den Hold liefert und `Choose` den Primary, beweist das.

1. Vorrang Szenario > Hold > Vorschlag: Familie/Invalidierung kommen aus `Shown`, nicht aus `Choose`.
2. Nach Hold-Ende (veröffentlichter CountSet ohne `Held`, `HoldLabel=Proposal`): `Shown` = Primary, `source=proposal`. Das ist ein Exporter-Test des veröffentlichten Zustands, kein HOLD-4-Test der Phasen-Tabelle.
3. Szenario gewählt, anderer Count gehalten: `Shown` = ScenarioPattern, `source=scenario`, `frozen=true`; `heldSince` darf stehen, `source` nicht `held`.
4. Frozen Hold: `HoldNeedsReview=true`, `source=held`, `frozen=true`; Pattern aus `HeldPattern`. Extra: `Held` gesetzt, `HeldPattern` null → `Published=false`, kein `shown-v1`, nicht `complete`.
5. Kein Count: `Shown` null, `Published=false`, nicht `complete`.
6. Proposal-only Regression: Fake nur Primary, `Shown` delegiert an `Choose`. Serialisierte alte Schlüssel identisch zu einem Gold-JSON der heutigen Choose-Ausgabe. Zusätzlich `contract` und `source=proposal`.
7. Choose-Fallback (keine Methode `Shown`): Pattern aus `Choose`, **kein** `shown-v1`, `IsShownSample` falsch, `Hub.complete` weiter wahr wenn `Published` vom Choose-Pattern kommt.
8. Hub: bestehender Test `Hub_marks_row_incomplete_until_all_three_closed_states_exist` bleibt grün **ohne** `shown-v1` (complete hängt nicht am Contract). `IsShownSample` extra testen.
9. Writer: Slice ohne neue Felder enthält die neuen Schlüssel nicht. `frozen: false` kommt nicht vor. Zeile mit Source enthält `contract`/`source` additiv, camelCase unter `elliott`.
10. Bestehende Tests: RJBO-Linien, Stale, Orderflow, Trend Risk — unverändert grün.

Live-Abnahme (nicht CI): nach Deploy eine 30m-Zeile gegen das Elliott-Fenster: Proposal ohne Hold; Hold eines Lattice-Counts der nicht Primary ist; Szenario ungleich Hold; Hold durch Preis invalidiert; danach wieder Proposal.

---

## 9. Docs (im Exporter-PR)

`docs/STAND.md` (gewinnt):

- Tabelle der drei Elliott-Fenster A/B/C mit `2026-12-30T08:26:00Z` als gemeldetem DLL-Tausch und Platzhalter `T_exporter` (nach Deploy die genaue Uhr nachtragen). Hinweis: Cutoff ist Betriebszeit, nicht Git-SHA; `293c3f4` ist der 28.12.
- `complete` für RJBO2 bleibt wie heute. Elliott-Shown zusätzlich `elliott.contract == shown-v1` und `source`. Fehlt das, Elliott-Felder nicht als Chart-Parität lesen. Geschriebenes `complete: true` nicht neu berechnen.
- Eingebauter Stand: nach Merge Exporter-SHA eintragen.
- Verbote: Fenster mischen; B als Shown lesen; `s1Score`-Regeln auf RJBO2; Orders.

`docs/EXPORTER.md`:

- Elliott-Absatz: Shown-Vorrang, Quelle `CountSet.Shown`, keine eigene Hold-Logik.
- `reading` = Vorschlags-Schlüssel; Shown = `family` … `invalidation*`; `source` trennt die Modi.
- Neue Felder. `complete` unverändert definiert; Chart-Parität über `shown-v1`.
- Abnahme: 30m-Zeile = Chart-Shown und gleiche Invalidierung; `source` unterscheidet Hold von Vorschlag.
- Deploy: Quantower **vollständig beenden** vor jedem DLL-Copy (strenger als der heutige Satz „neu starten oder Indikatoren neu laden“). `ElliottWave.Core.dll` nicht aus dem Exporter-Ordner ersetzen. Zeitpunkte notieren: Quantower zu, Copy fertig, Quantower wieder oben = `T_exporter`. API-Pfad neu suchen (`v1.147.18` war der Stand 27.12.).

`docs/HYPOTHESEN.md`:

- Kurzer Kasten am Anfang, ohne H1–H4 umzuschreiben: die eingefrorene Stichprobe und alle Elliott-Felder vor `2026-12-30T08:26:00Z` sind Vorschlag. Hold/Szenario zählen erst in Fenster C. `direction` bleibt Muster-Richtung. `reading` ist nicht die Shown-Identität.

`docs/RJBO2-PLAN.md`:

- **§7.2 ändern**, nicht nur hinten ergänzen. Heute: „Trend Counter und Elliott bleiben unverändert.“ Neu: Trend Counter unverändert; Elliott-Felder additiv (`shown-v1` / `source`), Linienvertrag RJBO2 unverändert. Sonst stehen zwei geltende Sätze im selben Dokument (`STAND.md` gewinnt nur gegen andere Dateien).
- Abschnitt 8 bleibt uneingefroren.

---

## 10. Deploy ALTrading

1. Quantower vollständig schließen. Nicht nur Charts schließen.
2. Exporter: `Exporter.Quantower.dll`, `Exporter.Core.dll`, `TDSequential.Engine.dll` nach `Settings\Scripts\Indicators\` und dieselbe `Exporter.Core.dll` in den `bin`-Ordner der laufenden Version, falls dort eine alte liegt.
3. EW nur wenn W1 oder #112 gebaut wird: EW-DLLs analog. `ElliottWave.Core.dll` nicht mit einer Exporter-Kopie überschreiben.
4. Uhr notieren: Close, Copy, Restart (`T_exporter`, UTC und Wien). In `STAND.md` nachtragen.
5. Erste 1m-Zeile mit `elliott.contract=shown-v1` gegen das 30m-Fenster halten. `complete` darf dabei wie bisher von RJBO/Orderflow abhängen.
6. Keine Order, kein Hebel, kein AI-Subaccount.

Rollback: Schritt 1–4 mit den vorigen DLLs. JSONL nicht löschen und nicht umschreiben. Fenster C endet am Rollback-Zeitpunkt.

---

## 11. Was dieser Plan nicht tut

- Keine Order, kein Hebel, kein AI-Subaccount.
- Keine Änderung an RJBO-Linien, `RjboContract`, Trend-Engine, `btc-closed.jsonl` außer additiven `elliott.*`.
- Kein Umbau von `Hub.complete` auf `shown-v1`.
- Kein Einfrieren von RJBO2 Abschnitt 8.
- Kein Umschreiben von H1–H4.
- Kein zweites Shown im Exporter, kein `ShownSource`, keine Szenario-Id-Heuristik.
- Kein Bündeln mit EW #112.
- Kein Stempeln von `shown-v1` auf dem Choose-Fallback.

---

## Review (unabhängig)

Ein separater Reviewer hat den Entwurf gegen EW `293c3f4` und den Exporter-Code geprüft. Urteil: **approve-with-fixes**. Kein Befund wurde verworfen.

| Befund | Schwere | Aufnahme |
|---|---|---|
| `WhenWritingNull` lässt `false` nicht weg | blocker | Flags als `bool?`; Test verbietet `"frozen":false` |
| `Hub.complete` + `shown-v1` bricht den RJBO2-Zählfilter | wichtig | `complete` unverändert; Shown-Stichprobe über `elliott.contract` |
| Drei Source-Pfade = zweite Shown-Logik | wichtig | nur `HoldLabel.Name`; kein `ShownSource` |
| Choose-Fallback mit `shown-v1` vergiftet Fenster C | wichtig | Vertrag nur nach echtem `Shown()`-Aufruf |
| Cutoff steht nicht in Git | wichtig | als Betriebszeit markiert; SHA-Datum 28.12. nicht als 30.12. |
| `ShownSource` unnötig, `SelectedScenarioId` nötig | wichtig | W1 geschrumpft; E1 unabhängig |
| `ForPanel` ist nicht das Live-Panel | wichtig | W1 stellt Panel/Narrative auf `Shown`; ForPanel nur Hygiene |
| `reading` bleibt Vorschlags-Schlüssel | wichtig | Docs/HYPOTHESEN-Kasten |
| `RJBO2-PLAN.md` §7.2 intern widersprüchlich | wichtig | §7.2 selbst ändern |
| Invalidierungstick-Test prüft EW nicht | nits | als Exporter-Zustandstest benannt; Extra-Fall Held ohne Pattern |
| Record-Ctor / HoldLabel-Reflection | nits | letzter Default-Parameter; Typ `ElliottWave.HoldLabel` |

Bestätigt ohne Korrektur: Choose statt Shown; eine Wahrheit in `CountSet.Shown`; `Publish`-Payload; #112 ändert den Kanal nicht; Core-Tests ohne Quantower; additive JSON vs. byte-identische alte Schlüssel; drei Fenster; Deploy vollständig schließen; RJBO unangetastet.
