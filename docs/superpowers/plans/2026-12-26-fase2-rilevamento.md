# Fase 2: rilevamento in sola lettura

**Spec:** docs/ISTRUZIONI.md, docs/PIANO.md. Esecuzione: in questa sessione, test prima del codice.

## Vincoli
- Nessuna modifica al sistema. Nessun handle aperto sui giochi e nessuna lettura di memoria: i processi si leggono da WMI `Win32_Process`.
- Dato non affidabile = "da controllare a mano".
- Nessun nome utente, percorso, hardware o marca di volante nel codice. I nomi dei processi stanno in `process-rules.json`.
- La lista intoccabili ha la precedenza. Ciò che non è in elenco resta "Lascia stare".

## Passi
1. `Core`: percorsi Windows, lettura VDF, ricerca giochi (Steam, programmi installati, a mano) e del processo di gioco.
2. `Core`: CPU (P/E core, CCD), monitor, portatile, compatibilità. Test con PC finti.
3. `Core`: categorie dei processi, figli, PID riusato, uso di CPU e disco.
4. `Core`: configurazione JSON con versione, report senza nome utente.
5. `Windows`: letture vere. `App`: finestra WPF (Hardware, Giochi, Processi) e `--report <file>`.
6. GitHub Actions: test, compilazione, prova di `--report`, zip.

## Casi da non sbagliare
- "Assetto Corsa" non deve assorbire i processi di "Assetto Corsa Competizione".
- Disco Steam scollegato o manifest rotto: si salta, senza errori.
- Figlio con PID del padre riusato: non eredita la categoria.
- Processo senza percorso leggibile: non si rallenta.
- CCD non deducibile (cache L3 piccole): "da controllare a mano".
