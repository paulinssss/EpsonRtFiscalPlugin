# EpsonRtFiscalPlugin

Plugin **SyrveFront POS** per l'integrazione nativa delle **stampanti fiscali Epson RT** su rete locale LAN tramite web service HTTP/SOAP `fpmate.cgi` (**ePOS-Print XML**).

Il progetto supporta la compilazione duale da un unico sorgente per **SyrveFront API V8** (`8.7.6032`) e **SyrveFront API V9** (`9.5.6059`).

## Funzionalità implementate
- **Registratore fiscale nativo SyrveFront (`ICashRegisterFactory` / `ICashRegister`)** con endpoint LAN `http(s)://<IP>:<Porta>/cgi-bin/fpmate.cgi?timeout=<ms>&reply_decimal_separator=.`, buste SOAP conformi e rilevamento automatico della matricola RT a 11 caratteri (`getSerialNumber` con fallback automatico `directIO 3217` + `rtType` da `1-138` e fallback manuale in configurazione).
- **Display cliente live su modifiche ordine**: sottoscrizione reattiva a `OrderChanged` e `ScreenChanged` (con debounce e invio asincrono non bloccante) per mostrare in tempo reale articoli aggiunti, clienti/ospiti, sconti e totale sul display 2x20 della stampante (`displayText` / `clearText`), oltre ai hook `CustomerDisplayText` / `CustomerDisplayIdle`.
- **Documento Commerciale di vendita (`DoCheque` → `printerFiscalReceipt`)**:
  - Mappatura dinamica Aliquote IVA → Reparti RT (`department` `1..99`) tramite tabella nativa BackOffice `FiscalRegisterTaxItems`.
  - Mappatura Pagamenti → `paymentType:index` (`0:0`, `1:0`, `2:1`, `2:2`, `2:3`, `3:1`, `4:1`, `5:0`, `5:3`, `6:1`) tramite tabella nativa BackOffice `FiscalRegisterPaymentTypes`, con ordinamento pagamenti non contanti prima dei contanti e quadratura per evitare `Error 21` su elettronici.
  - Sconti e maggiorazioni su riga (`printRecItemAdjustment`) e su subtotale (`printRecSubtotalAdjustment`), apertura cassetto su contanti (`openDrawer`), messaggi testata/piede (`printRecMessage`).
- **Scontrino Smart (E-Receipt) con Tagliandino QR Non Fiscale** (FP-81 II RT / FP-90 III RT fw `>= 8.xxx`):
  - Modalità configurabile (`PaperStandard`, `DigitalSmartOnly`, `DigitalSmartWithQrSlip`) + **pulsante 1-tap sulla schermata pagamenti** per commutare al volo tra **Cartaceo** e **Smart QR** sul singolo ordine.
  - Flusso a due fasi con idempotenza fiscale: Fase 1 paperless (`directIO 1133` + `directIO 1132`), risoluzione ibrida URL QR (`BaseUrl` gestionale oppure `directIO 9226` Scontrinosmart), Fase 2 tagliandino non fiscale compatto (`printNormal` + `printBarCode QRCODE2`).
  - Fallback automatico trasparente a `PaperStandard` (con `resetPrinter`) se la stampante risponde `Error 18` sui comandi `1132`/`1133`.
- **Lotteria degli Scontrini sulla schermata pagamenti**: pulsante dedicato (`AddButtonToPaymentScreen`) che apre la tastiera touch nativa Syrve (`ShowKeyboard`, max 8 caratteri alfanumerici, compatibile con lettore barcode), valida il codice, aggiorna la caption del pulsante (*"Lotteria: XXXXXXXX"*) e invia `<printRecLotteryID>` alla stampa dello scontrino fiscale.
- **Annullo Scontrino Completo vs Reso Merce Parziale**:
  - Persistenza automatica della **Quadrupla Fiscale** (`serialNumber`, `zRepNumber`, `fiscalReceiptNumber`, `receiptISODateTime`) in archivio locale JSON (`%ProgramData%\Syrve\EpsonRtFiscalPlugin\receipts_<deviceId>.json`).
  - Rimborso completo Syrve (**Full Refund**) → **Annullo Scontrino automatico** (`<printRecMessage messageType="4" message="VOID zzzz nnnn ddmmyyyy serial" />` con fallback righe conforme alla guida Epson Rev U Sez. 5.6.2, senza popup "Inversione/Cancellazione").
  - Rimborso parziale Syrve → **Documento di Reso Merce** (`<printRecMessage messageType="4" message="REFUND ..." />` + `<printRecRefund>` / `<printRecItem>` conforme alla guida Epson Rev U Sez. 5.5 / 11.28).
  - Se lo scontrino originario non è presente nell'archivio locale, guida l'operatore con popup touch nativi Syrve (scelta tra scontrini recenti o inserimento manuale).
- **Stampe Non Fiscali e Copie di Cortesia Fattura (`PrintText` → `printerNonFiscal`)**: parser completo del `Document.Markup` Razor di Syrve verso `<printNormal>` con mappatura font (`f0→1`, `f1→2`, `f2→4`) e allineamenti.
- **Chiusura Giornaliera (Report Z) automatica e manuale + controllo Periodo Inattivo**:
  - Verifica automatica di `<rtNoWorkingPeriod>` (`queryPrinterStatus statusType="1"`, comando `1-138`) sia all'avvio della stampante (notifica su SyrveFront) sia prima di ogni scontrino (popup touch con pulsante diretto per eseguire la Chiusura Z e proseguire con lo scontrino).
  - Eseguibile sia alla chiusura turno Syrve (`DoZReport`) sia manualmente dal **Menu Plugin** (*Epson RT - Chiusura Giornaliera (Z)* con conferma touch), insieme a *Lettura X* e *Reset Stampante* (`resetPrinter`).
- **Gestione errori e resilienza**: traduzione di `EPTR_REC_EMPTY`, `EPTR_COVER_OPEN`, `PRINTER ERROR`, `FP_NO_ANSWER` in messaggi chiari localizzati (`DeviceException`) per il flusso retry nativo di Syrve, più `resetPrinter` manuale e opzionale automatico su stato sporco.
- **Localizzazione multilingua**: `.resx` e satellite assemblies (`en-US`, `it-IT`, fallback in Inglese) sincronizzati dinamicamente con `CurrentCultureChanged`.

## Requisiti tecnici
- **Target Framework**: `.NET Framework 4.7.2` (`net472`)
- **API SyrveFront**:
  - **V8**: `Resto.Front.Api.V8` versione `8.7.6032`
  - **V9**: `Resto.Front.Api.V9` versione `9.5.6059`
- **Dipendenze**: `System.Reactive` `4.2.0`, `Newtonsoft.Json` `13.0.3`
- **LicenseModuleId**: `21112901`

## Struttura del progetto
```text
EpsonRtFiscalPlugin/
├── Configuration/
│   └── EpsonDeviceSettings.cs          # Parametri dispositivo e valori di default
├── Devices/
│   ├── ActiveRegisterRegistry.cs       # Registro istanze EpsonCashRegister attive
│   ├── EpsonCashRegisterFactory.cs     # Factory registratore fiscale (ICashRegisterFactory)
│   ├── EpsonCashRegister.cs            # Implementazione ICashRegister (compatibile V8 e V9)
│   └── RefundReferenceResolver.cs      # Risoluzione quadrupla fiscale + fallback touch
├── Localization/
│   ├── Resources.resx                  # Risorse neutre (Inglese)
│   ├── Resources.en-US.resx            # Risorse Inglese (en-US)
│   ├── Resources.it-IT.resx            # Risorse Italiano (it-IT)
│   └── Strings.cs                      # Facade tipizzata su ResourceManager
├── Mapping/
│   ├── EpsonTaskMapper.cs              # Mappatura IVA, pagamenti, sconti e lotteria
│   └── SyrveMarkupParser.cs            # Parser Document.Markup Syrve -> printNormal
├── Protocol/
│   ├── EpsonModels.cs                  # DTO comandi fiscali/non fiscali
│   ├── EpsonProtocolException.cs       # Eccezione protocollo Epson RT
│   ├── EpsonResponse.cs                # Risposta XML e blocco addInfo
│   ├── EpsonXmlBuilder.cs              # Generazione buste SOAP ePOS-Print XML
│   ├── EpsonXmlResponseParser.cs       # Parsing risposta SOAP/XML
│   ├── IEpsonRtClient.cs               # Interfaccia client Epson RT
│   └── EpsonRtClient.cs                # Client HTTP/SOAP thread-safe (fpmate.cgi)
├── Services/
│   ├── LotteryCodeStore.cs             # Store in memoria codici Lotteria per OrderId
│   └── OrderDisplayMonitor.cs          # Aggiornamento live display su OrderChanged/ScreenChanged
├── Storage/
│   ├── FiscalReceiptRecord.cs          # Modello quadrupla fiscale persistita
│   └── FiscalReceiptStore.cs           # Archivio JSON locale atomico
├── UI/
│   ├── LotteryPaymentButtonManager.cs  # Pulsante Lotteria Scontrini su pagina pagamenti
│   └── PluginsMenuManager.cs           # Voci Menu Plugin (Chiusura Z, Lettura X, Reset)
├── EpsonRtFiscalPlugin.cs              # Entry point IFrontPlugin
├── EpsonRtFiscalPlugin.csproj          # Progetto dual-target V8 / V9
├── Manifest.xml                        # Manifest SyrveFront API V8
├── Manifest.V9.xml                     # Manifest SyrveFront API V9
├── README.md
└── CHANGELOG.md
```

## Compilazione

### Build per SyrveFront API V8
```powershell
dotnet build EpsonRtFiscalPlugin.csproj -c Release -p:SyrveApiVersion=V8
```
Cartella di output pronta per il POS:
`bin\Release\Resto.Front.Api.EpsonRtFiscalPlugin.V8\`

### Build per SyrveFront API V9
```powershell
dotnet build EpsonRtFiscalPlugin.csproj -c Release -p:SyrveApiVersion=V9
```
Cartella di output pronta per il POS:
`bin\Release\Resto.Front.Api.EpsonRtFiscalPlugin.V9\`

## Installazione e configurazione in SyrveFront
1. Compilare la versione corrispondente al terminale SyrveFront (`V8` oppure `V9`).
2. Copiare l'intera cartella di output (`Resto.Front.Api.EpsonRtFiscalPlugin.V8` o `Resto.Front.Api.EpsonRtFiscalPlugin.V9`, inclusi `Manifest.xml`, `Newtonsoft.Json.dll` e le cartelle lingua `en-US` / `it-IT`) nella cartella `Plugins` di SyrveFront.
3. Configurare il registratore fiscale `EpsonRtFiscalPrinter` nel terminale:
   - **IP / Hostname** e **Porta** (`80` HTTP o `443` HTTPS)
   - **Tabella Aliquote IVA (`FiscalRegisterTaxItems`)**: inserire il numero reparto RT (`1..99`) nel campo `Id`
   - **Tabella Pagamenti (`FiscalRegisterPaymentTypes`)**: usare il formato `paymentType:index` (es. `0:0` Contanti, `2:1` Bancomat, `2:2` Carta di Credito, `3:1` Ticket, `5:0` Non Riscosso, `5:3` Segue Fattura)
