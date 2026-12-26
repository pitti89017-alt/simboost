Voglio che costruisci **SimBoost**, un'applicazione desktop universale per Windows 10 (22H2) e 11 che prepara il PC quando avvio un simulatore di guida e rimette tutto com'era quando chiudo il gioco. Obiettivi, in ordine: 1) frametime costanti (1% e 0.1% low), 2) latenza di input bassa, 3) FPS medi.

## Prima di iniziare
- Controlla di essere in Windows nativo (non WSL) e che ci siano .NET 10 SDK e Git. Se manca qualcosa, dimmelo, spiega come installarlo e chiedi prima di farlo.
- Controlla che "Tutorial SimBoost.md" sia nella cartella. Se manca, chiedimelo: non riscriverlo a memoria.
- Salva queste istruzioni in CLAUDE.md (o in un file richiamato da lì) e tieni STATO.md con cosa è fatto, cosa manca e cosa non è testato, così puoi riprendere in una nuova sessione.
- È un'app desktop, non un sito: ignora le regole e le skill pensate per siti web e Vercel. Usa Git in locale; chiedimi prima di creare un repository online, fare push, unire o pubblicare.
- Mentre sviluppi e nei test automatici non modificare le impostazioni, i processi o i servizi veri del mio PC: usa simulazioni. Le prove sul sistema reale si fanno solo dopo il mio ok, con il ripristino già testato.

## Come lavorare
- Rispondimi sempre in italiano e in modo semplice.
- Usa le skill disponibili: prima brainstorming e writing-plans, poi test-driven-development, systematic-debugging e verification-before-completion.
- Fammi approvare il piano prima di scrivere codice.
- Prima di usare un'API di Windows o uno strumento esterno, controlla la documentazione ufficiale. Se non sei sicuro, dillo.
- Non dire che una cosa funziona se non l'hai eseguita. Distingui tra "testato davvero", "testato in simulazione" e "non testato".

## Versione 1 e versioni successive
**Versione 1:** rilevamento di hardware e giochi, journal e ripristino, priorità dei processi in background, piano energetico, controllo delle attività di Windows, diagnosi, pagina Tutorial, misurazione A/B.
**Dopo, solo se chiedo:** chiusura e riapertura di app, avvio dei programmi compagni, sospensione di servizi, VR avanzata.

## App universale
La useremo io e un mio amico, con PC diversi. Non scrivere nel codice hardware, percorsi, nomi utente, monitor o marche di volante specifici.

- Al primo avvio rileva CPU (core, thread, P-core ed E-core, CCD), GPU, RAM, dischi, monitor (risoluzione, refresh, VRR), versione di Windows, desktop o portatile, periferiche USB, VR.
- Se un dato non è rilevabile in modo affidabile (per esempio VRR o Reflex), scrivi "da controllare a mano" invece di indovinare.
- Attiva solo le funzioni compatibili e spiega perché le altre non ci sono.
- Configurazione e profili separati per ogni PC, con esportazione e importazione. Un file importato non può far avviare programmi né eseguire comandi senza la mia conferma.
- Deve poterla usare una persona non esperta: installer autonomo (.NET incluso), primo avvio guidato, valori predefiniti prudenti, disinstallazione che ripristina tutto. Spiega l'avviso di SmartScreen che compare per le app non firmate.
- Nessuna telemetria e nessuna connessione a internet senza il mio consenso.

## Giochi
Assetto Corsa, Assetto Corsa Competizione, Assetto Corsa EVO, Assetto Corsa Rally, iRacing, Le Mans Ultimate, F1 25, Automobilista 2, RaceRoom, BeamNG.drive.

Rileva le installazioni dalle librerie Steam (libraryfolders.vdf e appmanifest, anche su più dischi), da EA app e da iRacing. Il manifest non indica sempre l'eseguibile giusto: al primo avvio di un gioco riconosci il processo dalla cartella di installazione e chiedimi conferma. Permetti di aggiungere giochi a mano.

## Sicurezza, regole non negoziabili
1. Anti-cheat: nessuna DLL injection, hook, lettura o scrittura della memoria dei giochi, driver kernel. Se l'accesso a un gioco protetto è negato, registralo e vai avanti, senza tentare aggiramenti (nemmeno dal registro).
2. Priorità del gioco: predefinito Above Normal, al massimo High, mai Realtime. Nessuna affinità forzata sul gioco.
3. Non disattivare Defender, firewall, Windows Update, VBS o Integrità della memoria, e non aggiungere esclusioni antivirus. Mostra solo lo stato.
4. Non toccare BIOS, overclock, tensioni, ventole.
5. Niente pulizia di RAM o standby list, modifiche al timer di sistema o tweak di registro non documentati.
6. Privilegi: l'interfaccia gira come utente normale. Le operazioni che richiedono amministratore stanno in un componente separato e minimo, che accetta solo comandi predefiniti e controlla chi lo chiama. I giochi e i programmi esterni non vanno mai avviati con privilegi elevati.

## Ripristino (la parte più importante)
- Prima di ogni modifica salva lo stato originale in un journal scritto in modo atomico.
- Per i processi salva PID, ora di avvio e percorso, per non modificare un processo diverso che ha riusato lo stesso PID.
- Ripristina alla chiusura dell'ultimo gioco, alla chiusura dell'app e, dopo crash o spegnimento, al successivo accesso, anche se l'avvio automatico dell'app è disattivato.
- Ripristina solo ciò che SimBoost ha cambiato e che nessuno ha modificato dopo.
- Pulsante "Ripristina tutto" e scorciatoia da tastiera.

## Funzioni

### 1. Rilevamento del gioco
Usa eventi di processo. Attenzione: Win32_ProcessStartTrace ed ETW richiedono di norma privilegi elevati. Proponi nel piano la soluzione migliore (componente elevato oppure controllo leggero ogni 2-3 secondi) con il costo di ciascuna. Gestisci launcher intermedi, riavvii del gioco e l'app avviata quando il gioco è già aperto. A riposo quasi zero CPU e meno di 100 MB di RAM.

### 2. Processi in background
Quattro categorie, modificabili:
- **Intoccabili:** Windows, audio, rete, antivirus, driver video, anti-cheat, software di volante, pedali e cambio (di qualsiasi marca), motion rig, VR, SimHub, CrewChief, overlay e telemetria, Trading Paints, Content Manager, Steam, EA app e launcher necessari.
- **Rallenta** (Below Normal ed EcoQoS): browser, sincronizzazione cloud, updater, launcher non usati, posta. Applicalo a tutti i processi figli.
- **Chiudi** (versione successiva, solo quelli che spunto): richiesta di chiusura gentile, mai kill forzato.
- **Lascia stare:** tutto il resto, compresi processi sconosciuti, Discord e OBS.

Riconosci i processi da percorso e firma digitale, non solo dal nome. Mostra uso di CPU, RAM, disco ed editore e spiega la categoria proposta. La lista intoccabili ha la precedenza su tutto.

### 3. Profilo di sistema durante il gioco
- Piano "Prestazioni elevate" o modalità di alimentazione "Prestazioni migliori": sui PC con Modern Standby esiste spesso solo il piano Bilanciato. Ripristina quello precedente.
- Sui portatili non applicarlo a batteria.
- Sospensione selettiva USB disattivata, per volante e pedali.

### 3 bis. Attività di Windows in background
Obiettivo: ridurre ciò che parte da solo mentre guido, solo con metodi documentati. Non si può bloccare tutto: non promettere di farlo.
- Prima della sessione controlla e segnala: aggiornamenti in download o installazione, riavvio in sospeso, scansione antivirus in corso, download di Ottimizzazione recapito e Steam, sincronizzazione cloud, indicizzazione intensa.
- Per Modalità gioco, Non disturbare automatico, pausa aggiornamenti e Ottimizzazione recapito guida l'utente alla pagina giusta: non forzarle con registro o trucchi.
- Durante il gioco segnala a Windows che schermo e sistema sono in uso (SetThreadExecutionState), e rimuovi la richiesta alla chiusura. Verifica se evita anche l'avvio della manutenzione quando si usa solo il volante.
- Non fermare né disattivare Windows Update, Defender, firewall, SysMain o servizi di sistema. L'unica eccezione, facoltativa e spenta, è la sospensione di Windows Search, con ripristino.
- Monitor della sessione: registra con poco peso quali processi e servizi hanno usato CPU, disco o rete mentre giocavo, e a fine sessione mostrami chi ha disturbato e cosa posso fare.

### 4. Diagnosi (mostra, spiega e apri la pagina giusta, senza cambiare nulla)
- Monitor al refresh massimo disponibile.
- VRR attivo, V-SYNC attivo nel pannello del driver e spento nel gioco, limite FPS di almeno 3 sotto il refresh (con Reflex attivo il limite può essere automatico).
- Funzioni della GPU rilevata: Reflex e DLSS, Anti-Lag e FSR, XeSS.
- Modalità gioco, HAGS, ottimizzazioni per giochi in finestra, registrazione Xbox Game Bar.
- RAM alla frequenza XMP/EXPO, Resizable BAR, driver video e chipset (versione installata).
- Volante su porta USB diretta.
- Download o aggiornamenti attivi (Steam, Windows Update, cloud).
- Temperature e throttling, solo se leggibili senza driver kernel.

### 5. Misurazione
Integra PresentMon (Intel, open source). Richiede amministratore o il gruppo "Performance Log Users": gestiscilo e spiegalo. Verifica la licenza e includila.
- Misura FPS medi, 1% low, 0.1% low, frametime, GPU busy e latenze che PresentMon fornisce.
- Scrivi chiaramente che il software non misura il ritardo reale tra volante e schermo.
- A/B: stessa pista, auto, meteo, avversari e impostazioni; almeno 3 prove per lato, alternate (A B B A A B) per non falsare i risultati con le temperature.
- Mostra media e variabilità; se la differenza è dentro il rumore, scrivi "nessun miglioramento dimostrato".

### 6. Interfaccia
Italiano, tema scuro, semplice: interruttore grande con lo stato, processi, profili per gioco, diagnosi, misurazioni, registro delle azioni. Icona nella tray, avvio con Windows facoltativo, modalità "simulazione" che elenca cosa farebbe senza farlo. Nessun overlay sopra i giochi, nessuna notifica mentre guido.

### 7. Pagina Tutorial
- Mostra i contenuti di "Tutorial SimBoost.md", che è nella cartella del progetto: un tutorial per scheda, con passi, affidabilità, fonte e come annullare.
- Mostra solo quelli adatti al PC rilevato (NVIDIA o AMD, Windows 10 o 11, portatile o fisso), con ricerca e la possibilità di vedere tutto.
- Pulsante "Apri impostazione" (indirizzi ms-settings o pannello corrispondente) e casella "Fatto" salvata per ogni PC.
- Prima di includerli, ricontrolla ogni tutorial sulle fonti ufficiali e sul PC: correggi percorsi e nomi sbagliati e dimmi cosa non hai potuto verificare.
- I testi stanno in file separati, modificabili senza ricompilare.

## Sii onesto sui risultati
I guadagni di solito sono piccoli. Non inventare percentuali. Ogni funzione si accende e si spegne da sola e va misurata. Se non produce una differenza misurabile, resta spenta.

## Tecnica
- C# con .NET 10 e WPF.
- Logica separata dall'accesso a Windows (dietro interfacce) e dall'interfaccia grafica.
- Configurazione JSON con numero di versione.
- README in italiano.

## Quando è finita (criteri di accettazione)
- Test automatici verdi per classificazione, intoccabili, journal, ripristino, PID riusato e hardware simulato (Intel ibrido, AMD a uno e due CCD, GPU AMD, portatile, più monitor).
- Uccidendo l'app o riavviando il PC a metà sessione, tutto torna com'era.
- Installazione e disinstallazione provate su un PC pulito.
- Ogni pulsante dei tutorial apre la pagina giusta, provato su Windows 11 (e su Windows 10, se disponibile).
- Sessione di almeno 30 minuti senza errori né disconnessioni del volante.
- Una checklist di prove manuali da fare sul PC del mio amico, con un report esportabile da mandarmi.

## Ordine di lavoro
1. Domande, piano e rischi
2. Rilevamento hardware, giochi e processi, in sola lettura
3. Journal e ripristino, con test
4. Priorità dei processi e piano energetico
5. Controllo attività di Windows, diagnosi e tutorial
6. Misurazione A/B
7. Installer, rifinitura, prove

Dopo ogni fase fermati, mostrami come provarla e aspetta il mio ok.
