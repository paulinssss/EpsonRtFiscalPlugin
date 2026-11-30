# Changelog

## [1.4.0] - 2026-11-30
### Aggiunto
- Supporto completo **Scontrino Smart (E-Receipt)** con **Tagliandino QR Non Fiscale** (FP-81 II RT / FP-90 III RT firmware `>= 8.xxx`):
  - Nuove impostazioni dispositivo: `Modalità Emissione Scontrino Predefinita` (`PaperStandard`, `DigitalSmartOnly`, `DigitalSmartWithQrSlip`), `URL Base Portale Scontrino Smart`, `Dimensione Modulo QR Code (2-8)` e `Intestazione Tagliandino QR`.
  - Fase 1 fiscale paperless tramite `<directIO command="1133" data="010102" />` (Digital Only, solo documento corrente) e `<directIO command="1132" data="0103<256 spazi>" />` (Anonimo UUID server).
  - Risoluzione ibrida URL QR Code: URL del portale gestionale se `EpsonSmartReceiptBaseUrl` è configurato, altrimenti interrogazione automatica `directIO 9226` (*READ SPECIFIC E-RECEIPT STATUS*) con estrazione `URL` + `UUID`.
  - Fase 2 non fiscale (`printerNonFiscal`) con `<printNormal data="..." />` e `<printBarCode codeType="QRCODE2" qRCodeAlignment="1" qRCodeSize="..." qRCodeErrorCorrection="1" code="..." />` conforme alla guida Epson Rev U.
  - Pulsante rapido 1-tap sulla schermata pagamenti (`SmartReceiptPaymentButtonManager` + `ReceiptEmissionOverrideStore`) per commutare al volo tra **Cartaceo** e **Smart QR** sul singolo ordine.
  - Idempotenza fiscale tra Fase 1 e Fase 2: in caso di errore stampa tagliandino QR la vendita fiscale resta chiusa senza duplicazioni e viene mostrata una notifica di avviso; `EmissionMode` e `QrCodeUrl` vengono salvati in `FiscalReceiptStore`.
  - Fallback trasparente su `PRINTER ERROR status="18"` da `1132`/`1133` (`resetPrinter` + ristampa in `PaperStandard` con notifica).

### Corretto
- Allineato l'attributo di `<printNormal>` da `text` a `data` in `EpsonXmlBuilder.BuildNonFiscalDocument` (conforme a Epson Rev U pag. 47).

## [1.3.0] - 2026-11-28
### Aggiunto
- Fallback automatico via comando nativo `directIO` **`3-217`** (`<directIO command="3217" data="01" />`) per recuperare la matricola fiscale RT a 11 caratteri su firmware `fpmate.cgi < 1.043` dove `<getSerialNumber />` non è disponibile, combinando `<responseData>` (`OP + SN + MOD + VENDOR`) con `<rtType>` ottenuto da `1-138` (es. `01010635EX99` + `M` → `99MEX010635`).

## [1.2.0] - 2026-11-28
### Aggiunto
- Controllo automatico dello stato **Periodo Inattivo** (`rtNoWorkingPeriod="1"`) tramite `<queryPrinterStatus operator="1" statusType="1" />` (comando nativo `1-138 – RT STATUS`):
  - **All'avvio (`Start()`)**: verifica lo stato RT, aggiorna lo stato del dispositivo e mostra una notifica di errore su SyrveFront se la stampante è in periodo inattivo.
  - **Prima dell'emissione scontrino (`DoCheque()`)**: verifica in tempo reale `rtNoWorkingPeriod` e, se attivo, mostra un popup touch nativo che avvisa l'operatore della necessità della chiusura fiscale offrendo il pulsante diretto **"Esegui Chiusura Z"** (con ripresa automatica della stampa scontrino) o **"Annulla"**.
- Parsing esteso dei campi RT in `EpsonXmlResponseParser` (`rtMainStatus`, `rtSubStatus`, `rtDailyOpen`, `rtNoWorkingPeriod`, `rtTrainingMode`, `fpStatus`).

## [1.1.6] - 2026-11-28
### Modificato
- Rimossi gli attributi `index` e `font` da `<printRecMessage messageType="4" ... />` in `BuildFiscalVoid` e `BuildFiscalRefund` per allineamento esatto agli esempi 11.28 / 11.29 della guida Epson Rev U.
- Rimosso il fallback legacy `ANNULLAMENTO N.` / `RESO MERCE N.` (tutte le stampanti sono RT).

## [1.1.5] - 2026-11-28
### Modificato
- In caso di **Full Void** con matricola RT valida, invio del solo comando di annullo automatico (`<printerFiscalReceipt><printRecMessage operator="1" messageType="4" index="1" font="1" message="VOID ..." /></printerFiscalReceipt>`) senza articoli/pagamenti (conforme a Sez. 11.29 guida Epson Rev U). Le righe manuali vengono inviate solo in fallback se la matricola è `ND`/`POS`/`VR` o se la stampante restituisce `INCOMPLETE FILE`.

## [1.1.4] - 2026-11-28
### Corretto
- Allineata la sintassi legacy di fallback alla specifica *Communication Protocol Version 8.1* (Sez. 10.1.1 / 10.2.1): aggiunto lo spazio obbligatorio dopo `N.` (`ANNULLAMENTO N. zzzz-nnnn del dd-mm-yyyy` e `RESO MERCE N. zzzz-nnnn del dd-mm-yyyy`).

## [1.1.3] - 2026-11-28
### Corretto
- Ripristinati gli attributi `index="1" font="1"` su `<printRecMessage messageType="4" ... />` in `BuildFiscalVoid` e `BuildFiscalRefund` per piena compatibilità con firmware `fpmate.cgi < 1.042` (risolve `PRINTER ERROR` `status="18"` su `lastCommand="78"`).
- Aggiunto fallback automatico in `EpsonRtClient` verso la sintassi legacy `ANNULLAMENTO N.zzzz-nnnn del dd-mm-yyyy` e `RESO MERCE N.zzzz-nnnn del dd-mm-yyyy` nel caso il firmware RT rigetti la keyword `VOID`/`REFUND` con `lastCommand=78, status=18`.

## [1.1.2] - 2026-11-27
### Aggiunto
- Nuovo parametro dispositivo **`Matricola Fiscale RT (11 caratteri, fallback)`** (`EpsonFiscalSerialNumber`) in `EpsonDeviceSettings` per firmware `fpmate.cgi < 1.042` che non restituiscono `<serialNumber>` in `<addInfo>`.
- Tentativo automatico di lettura matricola tramite `<getSerialNumber />` (`fpmate.cgi >= 1.043`) in `Start()`, con fallback alla matricola configurata.
- Parametro **`Usa printRecRefund per resi parziali (SET 14/58 = SI)`** (`EpsonUseNdcRefundMode`).

### Corretto
- `EpsonXmlBuilder.BuildFiscalVoid`: allineato alla guida ufficiale Epson Rev U (Sez. 5.6.2 / 11.29 / 11.30), includendo le righe di fallback (`beginFiscalReceipt`, righe, `printRecTotal`, `endFiscalReceipt`) dopo `<printRecMessage messageType="4" message="VOID ..." />` per evitare `INCOMPLETE FILE` su annulli manuali/semi-manuali o fuori EJ (ignorate automaticamente dall'RT quando l'annullo automatico da EJ va a buon fine).
- `EpsonXmlBuilder.BuildFiscalRefund`: allineato alla guida ufficiale Epson Rev U (Sez. 5.5 / 11.28) usando `<printRecMessage messageType="4" message="REFUND ..." />` + `<beginFiscalReceipt>` + `<printRecRefund>` (o `<printRecItem>`) + `<printRecTotal>` + `<endFiscalReceipt>`.
- `EpsonXmlResponseParser`: supporto anche ai tag legacy `<fiscalReceiptDate>` (`dd/MM/yyyy`) e `<fiscalReceiptTime>` (`HH:mm`) quando `<receiptISODateTime>` non è presente in `<addInfo>`.
- `RefundReferenceResolver`: se una ricevuta già archiviata ha `SerialNumber` vuoto, applica automaticamente la matricola configurata come fallback.

## [1.1.1] - 2026-11-27
### Corretto
- Disabilitato `IsCancellationSupported` in `GetCashRegisterDriverParameters()` per evitare il popup di SyrveFront ("Inversione o Cancellazione?") alla pressione di **Full Refund**, eseguendo direttamente l'annullo fiscale automatico.
- Aggiornato `EpsonXmlBuilder.BuildFiscalVoid` per emettere il comando Epson RT nativo di **Documento Commerciale emesso per Annullamento** (`<printRecMessage messageType="4" message="VOID zzzz nnnn ddmmyyyy serialNumber" />`).
- Rimosso il popup ridondante di scelta modalità annullo/reso su **Full Refund**: `FullVoid` viene selezionato automaticamente quando `IsProductRefund` è `false`.

## [1.1.0] - 2026-11-27
### Aggiunto
- Client HTTP/SOAP completo per registratori telematici Epson RT (`/cgi-bin/fpmate.cgi` con `reply_decimal_separator=.`), builder XML (`EpsonXmlBuilder`) e parser risposte `<response>` / `<addInfo>` (`EpsonXmlResponseParser`).
- Mappatura completa `EpsonTaskMapper` tra `ChequeTask` Syrve e comandi Epson RT (reparti IVA `1..99` da `FiscalRegisterTaxItems`, pagamenti `paymentType:index` da `FiscalRegisterPaymentTypes`, sconti/maggiorazioni di riga e subtotale, quadratura elettronici/resto, apertura cassetto).
- Distinzione automatica tra **Annullo Scontrino Completo** (`printRecVoid`) su rimborso integrale e **Documento di Reso Merce** (`printRecItemRefund`) su rimborso parziale, con archivio JSON locale della quadrupla fiscale (`FiscalReceiptStore`) e fallback guidato tramite popup touch nativi `IViewManager` (`RefundReferenceResolver`).
- Pulsante **Lotteria Scontrini** sulla schermata pagamenti (`LotteryPaymentButtonManager` + `LotteryCodeStore`) con popup tastiera touch nativo, validazione a 8 caratteri alfanumerici e invio di `<printRecLotteryID>` sullo scontrino fiscale.
- Monitoraggio reattivo dell'ordine (`OrderDisplayMonitor` su `OrderChanged` / `ScreenChanged`) per l'aggiornamento live del display cliente Epson RT all'aggiunta di articoli, clienti/ospiti e sconti.
- Parser `SyrveMarkupParser` per la stampa di preconti e copie di cortesia fattura via `printerNonFiscal` / `printNormal`.
- Voci nel **Menu Plugin** di SyrveFront (`PluginsMenuManager`): **Chiusura Giornaliera (Z)** manuale con conferma touch, **Lettura X** e **Reset Stampante** (`resetPrinter`), esposti anche via `DirectIo`.
- Traduzione localizzata (IT / EN) degli errori Epson RT (`EPTR_REC_EMPTY`, `EPTR_COVER_OPEN`, `PRINTER ERROR`, `FP_NO_ANSWER`).

## [1.0.0] - 2026-11-27
### Aggiunto
- Struttura iniziale del plugin `EpsonRtFiscalPlugin` con supporto di compilazione duale per **SyrveFront API V8** (`8.7.6032`) e **API V9** (`9.5.6059`).
- Entry point `EpsonRtFiscalPlugin` (`IFrontPlugin`) con `[PluginLicenseModuleId(21112901)]`, log della versione all'avvio e sincronizzazione lingua del terminale.
- Implementazione base di `EpsonCashRegisterFactory` (`ICashRegisterFactory`) ed `EpsonCashRegister` (`ICashRegister`) con gestione delle differenze di firma tra API V8 e V9.
- Localizzazione multilingua `.resx` (`en-US`, `it-IT`, fallback neutro in Inglese) con facade `Strings`.
- `Manifest.xml` (V8), `Manifest.V9.xml` (V9), `.gitignore` e `README.md`.
