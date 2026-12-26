# Tutorial SimBoost: impostazioni per giocare meglio

Ricontrollati online il 26/12/2026. "Verifica" dice cosa è stato confrontato con fonti ufficiali. Nessun passaggio è stato provato su un PC vero. I nomi delle voci possono cambiare tra versioni e lingue di Windows e dei driver.

Cambia una cosa alla volta, annota com'era prima e misura se cambia qualcosa.

**Affidabilità:** ★★★ fonte ufficiale · ★★ guida tecnica o produttore di hardware · ★ consiglio comune, da verificare

## Windows

### 1. Monitor alla frequenza massima ★★★
<!-- apri: ms-settings:display-advanced -->
1. Impostazioni > Sistema > Schermo > Schermo avanzato
2. In "Scegli una frequenza di aggiornamento" prendi il valore più alto

Annullare: rimetti il valore di prima.
Verifica: percorso confermato da Microsoft. Su Windows 11 il pulsante può aprire la pagina Schermo: scendi fino a "Schermo avanzato".
Fonte: https://support.microsoft.com/en-us/windows/hardware/display-graphics/change-the-refresh-rate-on-your-monitor-in-windows

### 2. Modalità gioco ★★★
<!-- apri: ms-settings:gaming-gamemode -->
1. Impostazioni > Giochi > Modalità gioco > Attivata

Di norma è già attiva. Riduce le attività in background durante il gioco, ma **non promette di fermare i download**.

Annullare: spegni l'interruttore.
Verifica: percorso e stato predefinito confermati da Microsoft.
Fonte: https://support.microsoft.com/en-ca/help/4028293/windows-using-game-mode-on-your-pc

### 3. Niente notifiche mentre guidi ★★★
<!-- apri: ms-settings:notifications -->
1. Impostazioni > Sistema > Notifiche
2. Apri "Attiva automaticamente Non disturbare"
3. Spunta "Quando si gioca"

Su Windows 10 la voce si chiama "Assistente notifiche".

Annullare: togli la spunta.
Verifica: Microsoft conferma l'attivazione automatica durante i giochi; i nomi esatti delle voci di Windows 11 non sono stati ricontrollati.
Fonte: https://support.microsoft.com/it-IT/Windows/Experience/notifications-and-do-not-disturb-in-windows

### 4. Mettere in pausa gli aggiornamenti prima di una gara importante ★★★
<!-- apri: ms-settings:windowsupdate -->
1. Impostazioni > Windows Update > Sospendi aggiornamenti
2. Scegli una data (entro 35 giorni da oggi)
3. Dopo la gara riprendi e installa gli aggiornamenti

La pausa è solo temporanea: gli aggiornamenti servono alla sicurezza. Su Windows 10 il supporto è terminato il 14 ottobre 2025 e le voci possono essere diverse.

Annullare: premi "Riprendi aggiornamenti".
Verifica: limite di 35 giorni confermato da Microsoft.
Fonte: https://support.microsoft.com/en-us/windows/deployment/updates-lifecycle/pause-updates-in-windows

### 5. Limitare i download degli aggiornamenti ★★★
<!-- apri: ms-settings:delivery-optimization -->
1. Impostazioni > Windows Update > Opzioni avanzate > Ottimizzazione recapito
2. Disattiva i download da altri PC, oppure limita la banda

Il limite vale per i download automatici, non per quelli avviati a mano.

Annullare: rimetti le opzioni di prima.
Verifica: confermato solo l'indirizzo della pagina; le voci non sono state ricontrollate.
Fonte: https://support.microsoft.com/en-us/windows/delivery-optimization-in-windows-dbcaf188-0cf9-427a-b791-a7c5d740a48c

### 6. Meno programmi all'avvio ★★★
<!-- apri: ms-settings:startupapps -->
1. Impostazioni > App > Avvio
2. Spegni solo quello che riconosci e non ti serve

Lascia attivi antivirus, driver audio e video, software del volante.

Annullare: riaccendi l'interruttore.
Verifica: confermato l'indirizzo della pagina.
Fonte: https://support.microsoft.com/en-us/help/4026268

### 7. Niente registrazione in background ★★
<!-- apri: ms-settings:gaming-gamedvr -->
1. Impostazioni > Giochi > Acquisizioni
2. Disattiva la registrazione in background

Lasciala attiva se salvi i replay video con Windows.

Annullare: riaccendi l'interruttore.
Verifica: confermato l'indirizzo della pagina; la voce compare solo in risposte della comunità Microsoft.
Fonte: https://windowsreport.com/disable-dvr-windows-11/

### 8. Ottimizzazioni per giochi in finestra (solo Windows 11) ★★★
<!-- apri: ms-settings:display-advancedgraphics; se: windows11 -->
1. Impostazioni > Sistema > Schermo > Grafica > Impostazioni predefinite
2. Attiva "Ottimizzazioni per giochi in finestra"

Riguarda i giochi DirectX 10 e 11 in finestra o senza bordi, non lo schermo intero esclusivo.

Annullare: spegni l'interruttore.
Verifica: percorso confermato da Microsoft.
Fonte: https://support.microsoft.com/en-us/windows/hardware/display-graphics/optimizations-for-windowed-games-in-windows-11

### 9. Pianificazione GPU con accelerazione hardware ★★
<!-- apri: ms-settings:display-advancedgraphics -->
1. Impostazioni > Sistema > Schermo > Grafica > impostazioni grafiche predefinite o avanzate
2. Attiva l'opzione e riavvia

L'effetto cambia da PC a PC: misuralo e, se peggiora, spegnila. La voce compare solo con scheda e driver compatibili.

Annullare: spegni l'opzione e riavvia.
Verifica: confermata solo la pagina Grafica.
Fonte: https://www.pcworld.com/article/2339130/should-you-enable-hardware-accelerated-gpu-scheduling-in-windows-11.html

### 10. Volante che si disconnette: sospensione USB ★
<!-- apri: control:powercfg.cpl -->
1. Pannello di controllo > Opzioni risparmio energia > Modifica impostazioni combinazione > Modifica impostazioni avanzate
2. Impostazioni USB > Sospensione selettiva USB > Disabilitato

La voce può non comparire su alcuni PC. SimBoost può farlo da solo durante il gioco e poi annullarlo (scheda Sessione).

Annullare: rimetti "Abilitato".
Verifica: Microsoft conferma l'impostazione, non i nomi dei passaggi del Pannello di controllo. Che risolva le disconnessioni del volante non è dimostrato.
Fonte: https://learn.microsoft.com/en-us/troubleshoot/microsoftteams/teams-rooms-and-devices/usb-selective-suspend-status-unhealthy

## Steam

### 11. Niente download mentre giochi ★★
<!-- apri: steam://open/settings -->
1. Steam > Impostazioni > Download
2. Disattiva "Consenti download durante il gioco"

Controlla anche le proprietà del singolo gioco, scheda Aggiornamenti: può avere una regola diversa.

Annullare: riattiva la voce.
Verifica: non confermato da fonti ufficiali. Il pulsante apre le impostazioni di Steam, se installato.
Fonte: https://steamcommunity.com/discussions/forum/0/2650881941765548263

## Scheda video NVIDIA

### 12. Immagine fluida con poco ritardo (monitor G-SYNC o compatibile) ★★
<!-- se: nvidia -->
1. Pannello di controllo NVIDIA > Configura G-SYNC > Attiva
2. Gestisci impostazioni 3D > Sincronizzazione verticale > Attiva
3. Nel gioco: V-SYNC disattivato
4. Limite FPS almeno 3 sotto il refresh, meglio con il limitatore del gioco (a 144Hz: 141 o meno)

Annullare: rimetti i valori di prima nel pannello e nel gioco.
Verifica: non confermato da fonti NVIDIA; la fonte è una guida tecnica.
Fonte: https://www.blurbusters.com/gsync/gsync101-input-lag-tests-and-settings/14/

### 13. NVIDIA Reflex ★★★
<!-- se: nvidia -->
1. Nelle opzioni del gioco, se presente, attiva Reflex

Con G-SYNC e V-SYNC del pannello, Reflex limita da solo gli FPS sotto il refresh.

Annullare: spegni Reflex nel gioco.
Verifica: pagina NVIDIA non raggiungibile durante il controllo.
Fonte: https://www.nvidia.com/en-us/geforce/guides/system-latency-optimization-guide

## Scheda video AMD

### 14. FreeSync e Anti-Lag ★★★
<!-- se: amd -->
1. Attiva FreeSync nel menu del monitor e controlla in AMD Software che risulti attivo
2. AMD Software > Giochi > Grafica > Radeon Anti-Lag > Attivato

Anti-Lag e Radeon Chill non funzionano insieme. In passato Anti-Lag+ ha causato ban in alcuni giochi online ed è stato ritirato: tieni i driver aggiornati e, se un gioco dà problemi, spegni la funzione per quel gioco.

Annullare: spegni Anti-Lag.
Verifica: pagine AMD non raggiungibili durante il controllo; i menu cambiano tra versioni del driver.
Fonte: https://www.amd.com/en/resources/support-articles/faqs/DH3-033.html

## BIOS (solo se sai cosa fai)

### 15. RAM alla velocità dichiarata: XMP, EXPO o DOCP ★★
1. In Gestione attività > Prestazioni > Memoria guarda la velocità attuale
2. Riavvia ed entra nel BIOS (spesso Canc o F2)
3. Attiva il profilo XMP, EXPO o DOCP, salva e riavvia

**È un overclock.** Se il PC non parte o è instabile, ripristina il BIOS (Clear CMOS) seguendo il manuale della scheda madre.

Annullare: disattiva il profilo nel BIOS.
Verifica: non ricontrollato. SimBoost non tocca il BIOS.
Fonte: https://www.asus.com/in/support/faq/1042256/

## Cosa non fare
- Non disattivare antivirus, firewall o Windows Update in modo permanente.
- Non usare "pulitori" di registro o di RAM.
- Non impostare il gioco in priorità "Tempo reale".
