# Stato

## Fatto
- Fase 1: piano approvato (`docs/PIANO.md`).
- Fase 2: rilevamento in sola lettura di hardware, giochi e processi; finestra con tre schede; report; aggiunta di un gioco a mano e conferma dell'eseguibile.

## Testato in simulazione
- Regole di giochi, hardware e processi, configurazione, report (`tests/`).

## Testato davvero (solo macchina virtuale Windows Server di GitHub)
- Avvio con `--report`: lettura di CPU, GPU, RAM, dischi, monitor, processi e firme.

## Non testato
- Finestra dell'app (mai vista).
- Windows 10 e 11 veri; portatile; GPU NVIDIA o AMD; CPU ibrida; più monitor.
- Ricerca dei giochi (Steam, EA app, iRacing) su un PC vero.
- Testi degli editori nelle regole "Rallenta": confermato solo il formato "Microsoft Corporation".
- Uso di memoria e CPU dell'app a riposo.

## Manca
- Ok dell'utente alla fase 2.
- Fasi 3-7. La modifica a mano delle categorie esiste nella logica ma non ancora nella finestra.
- Riconoscimento dei software di volante per marca: non previsto; i processi sconosciuti non si toccano.
