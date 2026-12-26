# Stato

## Fatto
- Fasi 1-3: piano, rilevamento, journal e ripristino.
- Fase 4: priorità ed EcoQoS in background, priorità del gioco (solo eseguibile confermato), piano energetico, sospensione USB, figli che ereditano la priorità, categorie modificabili, ciclo ogni 3 secondi. Parte in simulazione.

- Fase 5: controllo delle attività di Windows, diagnosi, schede Diagnosi e Tutorial, resoconto di fine sessione, schermo acceso durante il gioco.

- Fase 6: scheda Misurazione con PresentMon 2.6.1, confronto A B B A A B, Ctrl+Alt+M.

## Testato in simulazione
- Regole, journal, ripristino, sessione di gioco, batteria, piano mancante (`tests/`).

## Testato davvero (solo macchina virtuale Windows Server di GitHub, processi finti)
- Priorità, EcoQoS, piano energetico, sospensione USB, figlio ereditato, ripristino alla chiusura del gioco e dopo l'uccisione dell'app (`tests/windows-live.ps1`).

## Non testato
- Permessi da utente normale: la macchina di GitHub gira da amministratore. Piano energetico e sospensione USB potrebbero essere rifiutati sul PC vero (l'app lo scrive nel registro).
- Giochi veri, anti-cheat, volante, pedali, VR.
- Windows 10 e 11 veri, portatile e batteria, Modern Standby, GPU da gioco, CPU ibrida.
- Riavvio vero del PC, pulsanti, Ctrl+Alt+R, menu delle categorie.
- Effetto sulle prestazioni: nessuna misura, quindi nessun miglioramento dimostrato.

- Pulsanti "Apri impostazione": mai premuti. Da provare su Windows 11 e 10.
- Se `SetThreadExecutionState` impedisce la manutenzione automatica guidando solo col volante: non verificato.
- Tutorial: Steam, NVIDIA, AMD e BIOS non confermati su fonti ufficiali (vedi la riga "Verifica" di ogni scheda).

- Misurazione: sulla macchina di GitHub provata solo la cattura senza tracciamento dello schermo (quella con lo schermo non riporta fotogrammi lì). GPU busy e latenze non verificati.
- Misurazione: mai provata con un gioco vero, con un utente normale nel gruppo "Performance Log Users", né con un anti-cheat. Il comando per aggiungersi al gruppo non è stato eseguito.

## Da sistemare
- RAM a riposo misurata: circa 126-128 MB di working set (52-54 MB privati), sopra i 100 MB richiesti. Fase 7.
- CPU a riposo misurata: circa 0,7-1,2% di un core. Da ridurre (fase 7).

## Manca
- Fase 7.
- Sospensione facoltativa di Windows Search: rimandata, serve un componente amministratore separato (anche per ripristinarla). Da decidere con l'utente.
