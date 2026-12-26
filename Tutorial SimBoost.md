# Tutorial SimBoost: impostazioni per giocare meglio

Controllati online il 26/12/2026. I nomi delle voci possono cambiare un po' tra versioni e lingue di Windows e dei driver. Non sono stati provati sul tuo PC né su quello del tuo amico.

Cambia una cosa alla volta, annota com'era prima e misura se cambia qualcosa.

**Affidabilità:** ★★★ fonte ufficiale · ★★ guida tecnica o produttore di hardware · ★ consiglio comune, da verificare

## Windows

### 1. Monitor alla frequenza massima ★★★
1. Impostazioni > Sistema > Schermo > Schermo avanzato
2. In "Scegli una frequenza di aggiornamento" prendi il valore più alto

Annullare: rimetti il valore di prima.
Fonte: https://support.microsoft.com/en-us/help/4583945

### 2. Modalità gioco ★★
1. Impostazioni > Giochi > Modalità gioco > Attivata

Durante il gioco evita installazioni di driver e avvisi di riavvio di Windows Update. **Non ferma i download.**
Fonte: https://www.pcgamer.com/latest-windows-10-update-stops-future-updates-interrupting-your-game

### 3. Niente notifiche mentre guidi ★★★
1. Impostazioni > Sistema > Notifiche
2. Apri "Attiva automaticamente Non disturbare"
3. Spunta "Quando si gioca"

Fonte: https://support.microsoft.com/it-IT/Windows/Experience/notifications-and-do-not-disturb-in-windows

### 4. Mettere in pausa gli aggiornamenti prima di una gara importante ★★★
1. Impostazioni > Windows Update > Sospendi aggiornamenti
2. Scegli una data (massimo 35 giorni)
3. Dopo la gara riprendi e installa gli aggiornamenti

La pausa è solo temporanea: gli aggiornamenti servono alla sicurezza. Su Windows 10 il supporto è terminato il 14 ottobre 2025 e le voci possono essere diverse.
Fonte: https://support.microsoft.com/help/4028233

### 5. Limitare i download degli aggiornamenti ★★★
1. Impostazioni > Windows Update > Opzioni avanzate > Ottimizzazione recapito
2. Disattiva i download da altri PC, oppure limita la banda

Il limite vale per i download automatici, non per quelli avviati a mano.
Fonte: https://support.microsoft.com/en-us/windows/delivery-optimization-in-windows-dbcaf188-0cf9-427a-b791-a7c5d740a48c

### 6. Meno programmi all'avvio ★★★
1. Impostazioni > App > Avvio
2. Spegni solo quello che riconosci e non ti serve

Lascia attivi antivirus, driver audio e video, software del volante. Annullare: riaccendi l'interruttore.
Fonte: https://support.microsoft.com/en-us/help/4026268

### 7. Niente registrazione in background ★★
1. Impostazioni > Giochi > Acquisizioni
2. Disattiva la registrazione in background

Lasciala attiva se salvi i replay video con Windows.
Fonte: https://windowsreport.com/disable-dvr-windows-11/

### 8. Ottimizzazioni per giochi in finestra (solo Windows 11) ★★★
1. Impostazioni > Sistema > Schermo > Grafica
2. Attiva "Ottimizzazioni per giochi in finestra"

Riguarda i giochi DirectX 10 e 11 in finestra o senza bordi, non lo schermo intero esclusivo.
Fonte: https://support.microsoft.com/en-us/topic/3f006843-2c7e-4ed0-9a5e-f9389e535952

### 9. Pianificazione GPU con accelerazione hardware ★★
1. Impostazioni > Sistema > Schermo > Grafica > impostazioni grafiche predefinite o avanzate
2. Attiva l'opzione e riavvia

L'effetto cambia da PC a PC: misuralo e, se peggiora, spegnila.
Fonte: https://www.pcworld.com/article/2339130/should-you-enable-hardware-accelerated-gpu-scheduling-in-windows-11.html

### 10. Volante che si disconnette: sospensione USB ★
1. Pannello di controllo > Opzioni risparmio energia > Modifica impostazioni combinazione > Modifica impostazioni avanzate
2. Impostazioni USB > Sospensione selettiva USB > Disabilitato

La voce può non comparire su alcuni PC.

## Steam

### 11. Niente download mentre giochi ★★
1. Steam > Impostazioni > Download
2. Disattiva "Consenti download durante il gioco"

Controlla anche le proprietà del singolo gioco, scheda Aggiornamenti: può avere una regola diversa.
Fonte: https://steamcommunity.com/discussions/forum/0/2650881941765548263

## Scheda video NVIDIA

### 12. Immagine fluida con poco ritardo (monitor G-SYNC o compatibile) ★★
1. Pannello di controllo NVIDIA > Configura G-SYNC > Attiva
2. Gestisci impostazioni 3D > Sincronizzazione verticale > Attiva
3. Nel gioco: V-SYNC disattivato
4. Limite FPS almeno 3 sotto il refresh, meglio con il limitatore del gioco (a 144Hz: 141 o meno)

Fonte: https://www.blurbusters.com/gsync/gsync101-input-lag-tests-and-settings/14/

### 13. NVIDIA Reflex ★★★
1. Nelle opzioni del gioco, se presente, attiva Reflex

Con G-SYNC e V-SYNC del pannello, Reflex limita da solo gli FPS sotto il refresh.
Fonte: https://www.nvidia.com/en-us/geforce/guides/system-latency-optimization-guide

## Scheda video AMD

### 14. FreeSync e Anti-Lag ★★★
1. Attiva FreeSync nel menu del monitor e controlla in AMD Software che risulti attivo
2. AMD Software > Giochi > Grafica > Radeon Anti-Lag > Attivato

Anti-Lag e Radeon Chill non funzionano insieme. In passato Anti-Lag+ ha causato ban in alcuni giochi online ed è stato ritirato: tieni i driver aggiornati e, se un gioco dà problemi, spegni la funzione per quel gioco.
Fonti: https://www.amd.com/en/resources/support-articles/faqs/DH3-033.html · https://www.amd.com/en/resources/support-articles/faqs/DH-033.html

## BIOS (solo se sai cosa fai)

### 15. RAM alla velocità dichiarata: XMP, EXPO o DOCP ★★
1. In Gestione attività > Prestazioni > Memoria guarda la velocità attuale
2. Riavvia ed entra nel BIOS (spesso Canc o F2)
3. Attiva il profilo XMP, EXPO o DOCP, salva e riavvia

**È un overclock.** Se il PC non parte o è instabile, ripristina il BIOS (Clear CMOS) seguendo il manuale della scheda madre.
Fonte: https://www.asus.com/in/support/faq/1042256/

## Cosa non fare
- Non disattivare antivirus, firewall o Windows Update in modo permanente.
- Non usare "pulitori" di registro o di RAM.
- Non impostare il gioco in priorità "Tempo reale".
