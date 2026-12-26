# SimBoost

App desktop per Windows 10 e 11 che prepara il PC quando si avvia un simulatore di guida e rimette tutto com'era alla chiusura.

**Stato:** fase 2 di 7. Per ora legge hardware, giochi e processi e **non modifica nulla**. Vedi [STATO.md](STATO.md).

## Provarla
1. Su GitHub apri **Actions**, l'ultima esecuzione verde di **build**, e scarica **SimBoost-win-x64** (serve aver fatto l'accesso).
2. Estrai lo zip e avvia `SimBoost.exe`. Non serve installare .NET.
3. L'app non è firmata: se compare SmartScreen, scegli "Ulteriori informazioni" e poi "Esegui comunque", solo per lo zip scaricato da questo repository.
4. Premi **Esporta report** per salvare quello che ha rilevato. Rileggilo prima di condividerlo: elenca programmi e periferiche del PC.

Per toglierla: cancella la cartella estratta e `%APPDATA%\SimBoost`.
