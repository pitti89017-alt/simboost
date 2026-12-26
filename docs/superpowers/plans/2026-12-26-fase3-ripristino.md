# Fase 3: journal e ripristino

**Spec:** docs/ISTRUZIONI.md, sezione Ripristino.

- `Core`: journal JSON scritto in modo atomico, `ChangeManager` (applica e ripristina), sistema simulato salvato su file, inizio e fine sessione di gioco.
- `Windows`: voce `RunOnce` `!SimBoostRestore` (comando `--restore`), solo mentre c'è qualcosa da ripristinare.
- `App`: scheda Ripristino con sessione di prova, "Ripristina tutto", scorciatoia Ctrl+Alt+R, ripristino a chiusura app, spegnimento e riavvio dopo crash.
- Nessuna impostazione vera cambia: processi e piano energetico arrivano in fase 4.
- CI: prova su Windows di crash, voce di avvio e `--restore`; immagini della finestra.

## Casi da non sbagliare
PID riusato; valore cambiato da altri; crash tra journal e modifica; crash durante un aggiornamento; journal rovinato; ripristino che fallisce (si conserva e si riprova).
