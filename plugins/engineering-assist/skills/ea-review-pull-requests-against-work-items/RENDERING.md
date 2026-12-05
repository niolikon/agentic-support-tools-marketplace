# Rendering e persistenza Review v1

Il renderer 1.0.0 della skill Review usa Windows PowerShell 5.1 Desktop. Distribuire insieme `render-review.ps1`, `ReviewRendering.cs`, `ReviewValidation.cs` e `review.schema.json`. Lo script avvia il motore C# e usa il parser e lo schema v1 congelati. Tenere la directory temporanea del processo fuori dalla workspace da pubblicare.

## Acquisizione e invocazione

Invocare il validatore distribuito come processo separato.

```text
powershell.exe -NoLogo -NoProfile -NonInteractive -File validate-review.ps1 -Candidate <file> -Manifest <file> -SourceRoot <directory>
```

Il chiamante fidato deve catturare i due stream separatamente come byte, per esempio da un processo .NET con `StandardOutput.BaseStream` e `StandardError.BaseStream`, letti in parallelo entro limiti di tempo e dimensione. Con exit 0, salvare esattamente stdout in un file stabile. La pipeline testuale e l'operatore `>` di Windows PowerShell 5.1 convertono i byte e sono incompatibili con questa cattura. La forma JSON è una verifica del contratto. L'identità del produttore dipende dalla catena di acquisizione del chiamante.

```text
powershell.exe -NoLogo -NoProfile -NonInteractive -File render-review.ps1 -View <file>
powershell.exe -NoLogo -NoProfile -NonInteractive -File render-review.ps1 -View <file> -Publish -WorkspaceRoot <directory>
```

La prima modalità emette solo HTML su stdout binario. La seconda richiede il consenso alla persistenza locale e una root autorizzata. Emette una sola ricevuta JSON UTF-8 con LF finale e i campi `path`, `state`, `renderer_version`, `review_sha256` e `report_sha256`. Gli SHA-256 sono minuscoli. L'exit 0 indica completamento tecnico anche per una vista `incomplete` o `rejected`. Le fonti rimangono quelle della vista acquisita e le decisioni restano attribuite al validatore.

## Proiezione e limiti

La vista deve essere UTF-8 senza BOM, con il LF finale della vista di validazione. Il motore applica il limite di 1 MiB e i limiti di parsing del validatore. Il digest e il file `review.json` usano lo stesso buffer della vista. La coppia è limitata a 2 MiB. L'espansione HTML che supera il budget causa `PAIR_LIMIT` prima di emettere o pubblicare la coppia.

Ogni sezione ha un ID prefissato con `section-`. L'ordine è metadata, eventuali digest degli ingressi, scope, provenienza, fonti, requisiti, guideline, tecnica, copertura, limiti, citazioni e controlli. Scope e le collezioni di proiezione compaiono solo per la vista piena. Le righe hanno `data-row` e ID con prefisso `source-`, `result-`, `coverage-`, `citation-` o `check-`. Le righe sono ordinate per ID ordinale o, per la copertura, per `criterion_id`. Le proprietà seguono l'ordine ordinale e le liste di ID l'ordine ordinale dei rispettivi valori. I limiti seguono codice, riferimento, motivo e lista ordinale dei criteri. I controlli conservano la sequenza v1, validata per fase, codice, stato e ID. Le citazioni aggiungono `source_revision` dalla fonte collegata.

Gli elementi `span` e `a` con `data-path` marcano il testo esatto dei campi. I percorsi identificano la proprietà, la riga per ID e gli elementi di una lista per posizione a base zero. Gli `ol` con `data-path` marcano anche le liste vuote. `data-null="true"` distingue un valore nullo dal testo letterale. Il testo conserva Unicode, CR e LF, con un riferimento numerico per CR. Il layout usa solo CSS statico incorporato. I link interni uniscono ID di citazione, ID della fonte e ID del risultato verificati. Un U+0000 decodificato destinato al DOM produce `VIEW_UNREPRESENTABLE_NUL` prima di qualsiasi scrittura nella workspace.

Una vista `complete` può mostrare una contraddizione verificata. La forma piena `incomplete` conserva l'avviso, i dati ammessi, i controlli e le lacune. La forma diagnostica espone soltanto metadata, eventuale ID fidato, digest disponibili e controlli. Un `rejected` con proiezioni è una forma non valida. Le etichette di provenienza sono dichiarazioni attribuite.

## Pubblicazione e lettura

La root deve essere una directory locale stabile, esistente, con path assoluto e spelling effettivo, su volume Windows fisso compatibile con i controlli degli stream. Il chiamante deve avere autorizzazione per quella root e assicurare che la workspace mantenga la regola Git `/session_data/` distribuita dal template. Il nome finale è `session_data/reviews/<slug>--<yyyyMMddTHHmmssfffffffZ>/`. Lo slug usa l'ID work item da scope con fonte vincolata, in minuscolo ordinale fra 1 e 64 caratteri, oppure `diagnostic`. Il motore respinge nomi di device, alias, ADS e reparse point e verifica la forma canonica dei componenti. Il solo effetto dell'orologio è il nome finale.

Il motore crea in esclusiva uno staging `.stage-<nonce>` nello stesso parent della destinazione. Crea in esclusiva `review.json` e `report.html`, fa flush, chiude, rilegge e verifica inventario, lunghezze e uguaglianza con i buffer di proiezione. L'uguaglianza dei byte vincola anche i digest. Una sola rinomina, eseguita sull’handle dello staging e senza sostituzione, pubblica la directory. Una destinazione occupata, anche da un file, una coppia parziale o una variante di maiuscole, causa `PUBLISH_COLLISION`. I guasti possono lasciare staging isolati da conservare per la futura autorizzazione di cleanup. Dopo un'interruzione a ridosso della rinomina, ispezionare la destinazione prima di una successiva invocazione. La procedura lascia al chiamante le decisioni su ogni recupero e cleanup.

Il lettore accetta solo la directory finale canonica con esattamente due file regolari dai nomi esatti. Confronta SHA-256 dei byte di `review.json` con `/review_sha256` nel DOM e valida stato, versione e l'intera proiezione DOM oppure confronta tutti i byte di `report.html` con la stessa versione del renderer. Staging, file extra, file mancanti, byte troncati e proiezioni discordanti sono coppie incomplete o incoerenti. Una coppia integra può contenere una vista logicamente `incomplete` o `rejected`.

## Codici tecnici

- `RENDER_HOST`, `RENDER_USAGE`, `RENDER_START` indicano host, argomenti o avvio incompatibili.
- `VIEW_FRAMING`, `VIEW_SHAPE`, `VIEW_VERSION`, `VIEW_ORDER`, `VIEW_DUPLICATE_ID`, `VIEW_REFERENCE` e `VIEW_UNREPRESENTABLE_NUL` identificano viste non proiettabili.
- `JSON_ENCODING`, `JSON_SYNTAX`, `JSON_DUPLICATE_KEY`, `SCHEMA_INVALID`, `LIMIT_EXCEEDED` e i codici `SOURCE_*` o `INPUT_CHANGED` del parser e lettore congelati identificano errori di acquisizione, forma o limiti dei byte. `PAIR_LIMIT` riguarda il budget della coppia.
- `PUBLISH_PATH`, `PUBLISH_COLLISION`, `PUBLISH_STAGING_COLLISION` e `PUBLISH_VERIFY` identificano path incompatibili, occupanti o errori di verifica.
- `RENDER_PATH`, `RENDER_IO` e `RENDER_FAILURE` identificano altri errori tecnici del percorso, di I/O o del motore.

Gli errori producono exit non zero e un codice stabile su stderr, con una sintesi priva di input grezzo. Se la rinomina è già avvenuta prima di un errore di emissione della ricevuta, l'inventario e la verifica indipendente della directory determinano lo stato persistente. Gli snapshot osservano la preservazione nelle loro finestre. Le prove su copie e le interruzioni del processo non qualificano crash di sistema, ACL reali o enforcement Windows generale.
