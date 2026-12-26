# Stato

## Fatto
- Fase 1: piano approvato (`docs/PIANO.md`).
- Fase 2: rilevamento in sola lettura di hardware, giochi e processi.
- Fase 3: journal atomico, ripristino, PID riusato, voce RunOnce, "Ripristina tutto", Ctrl+Alt+R, sessione di prova con impostazioni finte.

## Testato in simulazione
- Regole, hardware, processi, journal e ripristino, inizio e fine sessione (`tests/`).

## Testato davvero (solo macchina virtuale Windows Server di GitHub)
- Lettura di hardware, processi e firme; apertura delle quattro schede.
- Ripristino di valori finti: dal comando della voce RunOnce e alla riapertura dell'app.

## Non testato
- Accesso o riavvio reale che lancia la voce RunOnce; spegnimento di Windows.
- Ripristino chiudendo la finestra, pulsanti, Ctrl+Alt+R.
- Windows 10 e 11 veri, portatile, GPU NVIDIA o AMD, CPU ibrida, più monitor, ricerca dei giochi.
- Testi degli editori nelle regole "Rallenta": confermato solo il formato "Microsoft Corporation".
- Uso di memoria e CPU a riposo.

## Manca
- Fasi 4-7.
- Fase 4: modifiche vere (priorità, EcoQoS, piano energetico, sospensione USB) e ciclo di controllo dei giochi (`SessionTracker` esiste, non è ancora collegato).
- Modifica a mano delle categorie dalla finestra.
