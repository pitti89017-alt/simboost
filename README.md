# SimBoost

App desktop per Windows 10 e 11 che prepara il PC quando si avvia un simulatore di guida e rimette tutto com'era alla chiusura.

**Stato:** fase 6 di 7. Mostra diagnosi e tutorial, e misura le prestazioni. Può ridurre la priorità dei programmi in background e cambiare il piano energetico durante il gioco. **Parte in simulazione**: non modifica nulla finché non lo accendi. Vedi [STATO.md](STATO.md).

## Provarla
1. Su GitHub apri **Actions**, l'ultima esecuzione verde di **build**, e scarica **SimBoost-win-x64** (serve aver fatto l'accesso).
2. Estrai lo zip e avvia `SimBoost.exe`. Non serve installare .NET.
3. L'app non è firmata: se compare SmartScreen, scegli "Ulteriori informazioni" e poi "Esegui comunque", solo per lo zip scaricato da questo repository.
4. Premi **Esporta report** per salvare quello che ha rilevato. Rileggilo prima di condividerlo: elenca programmi e periferiche del PC.

## Provare il ripristino
1. Scheda **Ripristino**, premi **Avvia sessione di prova**: i valori finti cambiano.
2. Apri Gestione attività e termina `SimBoost.exe` (chiuderlo dalla X ripristina subito).
3. Riapri SimBoost: i valori tornano quelli di prima e il registro lo dice.
4. Ripeti, ma invece di riaprirlo riavvia il PC: al nuovo accesso il ripristino parte da solo.

Si possono provare anche **Ripristina tutto** e **Ctrl+Alt+R**.

## Provare le modifiche vere
Fallo solo dopo aver provato il ripristino.
1. Lascia la simulazione, avvia un gioco e guarda nel registro cosa farebbe.
2. Scheda **Giochi**: con il gioco aperto premi **Aggiorna** e conferma l'eseguibile.
3. Scheda **Sessione**: accendi **Modifica davvero il PC**, con SimBoost aperto avvia il gioco.
4. In Gestione attività, scheda Dettagli, controlla la priorità; dopo aver chiuso il gioco deve tornare com'era (circa 15 secondi).

## Diagnosi e tutorial
- Nella scheda **Tutorial** premi ogni **Apri impostazione** e controlla che si apra la pagina giusta.
- I testi sono in `Tutorial SimBoost.md`, accanto all'eseguibile: si possono modificare senza ricompilare.

## Misurazione A/B
1. La prima volta: apri PowerShell come amministratore, poi esci da Windows e rientra.

```powershell
Add-LocalGroupMember -SID S-1-5-32-559 -Member "$env:USERNAME"
```
2. Apri il gioco, scrivi il nome del suo eseguibile nella scheda **Misurazione** e premi Ctrl+Alt+M in pista.
3. Fai almeno 3 prove per configurazione, nell'ordine che ti indica (A B B A A B), cambiando le opzioni a gioco chiuso.

Per toglierla: premi prima **Ripristina tutto**, cancella la cartella estratta e `%APPDATA%\SimBoost`.
