# Aggiornamento automatico

Approvato dall'utente, compresi il collegamento a internet e la pubblicazione delle versioni su GitHub.

- Ogni build su `main` pubblica una release `v1.2.<numero build>` con `SimBoost-Setup.exe`.
- L'app chiede il consenso su ogni PC (spento finché non si risponde sì); si spegne da "Altre opzioni"; un file importato non lo accende.
- Controllo all'avvio e ogni 6 ore. Si accetta solo l'installer di questo repository, con impronta SHA-256 uguale a quella di GitHub.
- Installa da sola all'avvio o quando la finestra è chiusa nell'icona; mai durante un gioco, una misura o con modifiche da ripristinare. Altrimenti mostra "Aggiorna ora".
- La stessa versione non si installa da sola due volte.
- Solo per la copia installata con l'installer.

Limite noto: l'impronta protegge da file rovinati, non da chi entra nell'account GitHub.
