# Stato

## Fatto
- Fasi 1-3: piano, rilevamento, journal e ripristino.
- Fase 4: priorità ed EcoQoS in background, priorità del gioco (solo eseguibile confermato), piano energetico, sospensione USB, figli che ereditano la priorità, categorie modificabili, ciclo ogni 3 secondi. Parte in simulazione.

- Fase 5: controllo delle attività di Windows, diagnosi, schede Diagnosi e Tutorial, resoconto di fine sessione, schermo acceso durante il gioco.

- Fase 7: installer senza amministratore, tray, avvio con Windows, interruttore grande, profili per gioco, esporta/importa, guida al primo avvio, report con registro e misure, checklist manuale.
- Nuova grafica (versione 1.1.0): menu in alto, Partenza con la pista e i semafori, pagina Misura con grafico. L'aggiornamento automatico non è stato fatto: aspetta un sì.
- Fase 6: scheda Misurazione con PresentMon 2.6.1, confronto A B B A A B, Ctrl+Alt+M.

- Aggiornamento automatico: release da `main`, consenso nell'app, controllo dell'impronta.

## Testato sul PC vero
- Aggiornamento automatico alla 1.2.29 (confermato dall'utente il 27/12/2026).
- Ripristino dopo aver terminato l'app (modifiche finte), gioco riconosciuto in simulazione, una breve sessione con le modifiche vere con volante, pedali e audio a posto (riferito dall'utente; gioco e PC non annotati).
- Prestazioni: l'utente riferisce un miglioramento (un confronto in Misura con B meglio di A). Numeri non visti e confronto non ripetuto: non è un guadagno confermato.

## Testato in simulazione
- Regole, journal, ripristino, sessione di gioco, batteria, piano mancante (`tests/`).

## Testato davvero (solo macchina virtuale Windows Server di GitHub, processi finti)
- Installazione, aggiornamento e disinstallazione a sessione aperta, `--tray`, seconda copia, `--quit` (`tests/windows-install.ps1`).
- A riposo, solo icona: CPU 0,8% di un core, RAM 32 MB di working set privato (colonna Memoria di Gestione attività), 121 MB di working set totale.
- Priorità, EcoQoS, piano energetico, sospensione USB, figlio ereditato, ripristino alla chiusura del gioco e dopo l'uccisione dell'app (`tests/windows-live.ps1`).

## Non testato
- Grafica: controllata solo sulle immagini della macchina di GitHub, in simulazione e con prove di esempio. Mai viste in movimento le animazioni, lo stato "Attivo", i menu aperti, lo schermo ingrandito (125%, 150%) e un PC vero.
- A riposo dopo la nuova grafica: 34 MB solo icona e 53 MB con la finestra aperta (working set privato, macchina di GitHub).
- Permessi da utente normale: la macchina di GitHub gira da amministratore. Piano energetico e sospensione USB potrebbero essere rifiutati sul PC vero (l'app lo scrive nel registro).
- Giochi veri, anti-cheat, volante, pedali, VR.
- Windows 10 e 11 veri, portatile e batteria, Modern Standby, GPU da gioco, CPU ibrida.
- Riavvio vero del PC, pulsanti, Ctrl+Alt+R, menu delle categorie.
- Effetto sulle prestazioni: nessuna misura ripetuta o verificata.

- Pulsanti "Apri impostazione": mai premuti. Da provare su Windows 11 e 10.
- Se `SetThreadExecutionState` impedisce la manutenzione automatica guidando solo col volante: non verificato.
- Tutorial: Steam, NVIDIA, AMD e BIOS non confermati su fonti ufficiali (vedi la riga "Verifica" di ogni scheda).

- Misurazione: sulla macchina di GitHub provata solo la cattura senza tracciamento dello schermo (quella con lo schermo non riporta fotogrammi lì). GPU busy e latenze non verificati.
- Misurazione: mai provata con un gioco vero, con un utente normale nel gruppo "Performance Log Users", né con un anti-cheat. Il comando per aggiungersi al gruppo non è stato eseguito.

## Criteri di accettazione ancora aperti
- Installazione su un PC pulito (provata solo sulla macchina di GitHub, che ha già .NET).
- Riavvio vero a metà sessione.
- Pulsanti dei tutorial su Windows 11 e 10.
- Sessione di 30 minuti con volante.
- Prove sul PC dell'amico (`docs/PROVE-MANUALI.md`).
- Mai premuti a mano: interruttore, profili, esporta/importa, avvio con Windows, menu dell'icona.

## Da sistemare
- RAM: sotto i 100 MB solo se si conta il working set privato; il working set totale è 121-147 MB.

## Manca
- Sospensione facoltativa di Windows Search: rimandata, serve un componente amministratore separato (anche per ripristinarla). Da decidere con l'utente.
- Unione del ramo `preparazione` in `main`: serve il sì dell'utente.
