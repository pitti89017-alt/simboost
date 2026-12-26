# Fase 6: misurazione A/B

- PresentMon 2.6.1 (Intel), scaricato dalla CI con impronta SHA-256 fissata, licenza inclusa; mai avviato come amministratore.
- `Core`: lettura del CSV (swap chain principale), FPS medi, 1% e 0.1% low, GPU busy, latenza di visualizzazione; confronto con sequenza A B B A A B, almeno 3 prove per lato, test t di Welch al 95%.
- `Windows`: controllo del permesso (gruppo S-1-5-32-559) e avvio di PresentMon.
- `App`: scheda Misurazione con conto alla rovescia, Ctrl+Alt+M, risultati.
- CI: cattura vera di una finestra animata, per verificare i nomi delle colonne.
