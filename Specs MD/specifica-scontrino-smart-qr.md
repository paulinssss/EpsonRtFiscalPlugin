# Specifiche Tecniche di Sviluppo: Scontrino Smart (E-Receipt) con Tagliandino QR Non Fiscale

La presente specifica tecnica definisce l'architettura, i flussi transazionali, la sintassi dei comandi e i modelli dati in C# per implementare nel plugin del software gestionale la gestione avanzata dello **Scontrino Smart (E-Receipt)** su Registratori Telematici Epson (modelli FP-81 II RT e FP-90 III RT con firmware versione 8.xxx o superiore).

Il modulo consente di dematerializzare l'emissione del documento commerciale fiscale e di produrre, in alternativa al tradizionale scontrino cartaceo esteso, un tagliandino compatto di cortesia non fiscale recante i dati salienti dell'ordine e un **QR Code** dinamico per l'accesso al documento fiscale online.

---

## 1. Architettura Funzionale e Obiettivi Operativi

Nei punti cassa, la stampa dello scontrino cartaceo completo comporta un elevato consumo di carta termica e tempi di attesa al banco. L'architettura proposta disaccoppia l'adempimento fiscale dalla consegna della ricevuta al cliente:

1. **Fase Fiscale (Paperless)**: Il documento commerciale viene registrato nel DGFE della stampante ed elaborato per l'invio telematico all'Agenzia delle Entrate, senza consumare carta fisica.
2. **Fase Gestionale (Mini-Tagliando con QR)**: Ricevuta la conferma di fiscalizzazione dalla stampante, il plugin invia un documento non fiscale di pochi centimetri contenente il numero ordine interno, il riepilogo importo, i riferimenti fiscali e il QR Code che punta all'URL del documento digitale.

```
+-----------------------------------------------------------------------------------+
|                            Software Gestionale (C#)                              |
+-----------------------------------------------------------------------------------+
       |                                                            ^
       | 1. HTTP POST: printerFiscalReceipt                         | 2. Risposta HTTP 200:
       |    (directIO 1133 + directIO 1132: Digital Only)          |    addInfo (DocNum, Z, Matricola)
       v                                                            |
+-----------------------------------------------------------------------------------+
|                        Registratore Telematico Epson                              |
|  - Fiscalizza nel DGFE                                                            |
|  - Nessuna stampa cartacea                                                        |
+-----------------------------------------------------------------------------------+
       |                                                            ^
       | 3. HTTP POST: printerNonFiscal                             | 4. Risposta HTTP 200:
       |    (printNormal + printBarCode QR Code)                    |    Tagliando emesso
       v                                                            |
+-----------------------------------------------------------------------------------+
|                       Emissione Fisica Mini-Tagliando                             |
|  - Lunghezza: ~4-5 cm                                                             |
|  - Contenuto: Ordine N, Totale, Data, QR Code link scontrino                      |
+-----------------------------------------------------------------------------------+
```

---

## 2. Configurazione del Plugin: Matrice delle Modalità di Emissione

Il plugin deve esporre nelle impostazioni del punto cassa un parametro di configurazione dedicato, permettendo all'esercente di stabilire la modalità di emissione predefinita o di selezionarla dinamicamente al momento della chiusura del conto.

### 2.1 Definizione Enumerativa in C#

```csharp
namespace Gestionale.Plugin.EpsonRt.Modelli
{
    /// <summary>
    /// Modalità operative per l'emissione del documento commerciale e della ricevuta cartacea.
    /// </summary>
    public enum ModalitaEmissioneScontrino
    {
        /// <summary>
        /// Stampa fiscale tradizionale completa su rotolo RT (nessun comando digitale).
        /// </summary>
        CartaceoStandard = 0,

        /// <summary>
        /// Fiscalizzazione 100% paperless nel DGFE con invio via e-mail al cliente o archiviazione cloud.
        /// Nessun documento cartaceo viene emesso dalla stampante.
        /// </summary>
        SoloDigitaleSmart = 1,

        /// <summary>
        /// Fiscalizzazione digitale nel DGFE seguita immediatamente dalla stampa di un
        /// tagliandino compatto non fiscale contenente dati ordine e QR Code di consultazione.
        /// </summary>
        DigitaleSmartConTagliandinoQR = 2
    }

    /// <summary>
    /// Parametri di configurazione specifici per il modulo Scontrino Smart.
    /// </summary>
    public class ConfigurazioneSmartReceipt
    {
        public ModalitaEmissioneScontrino ModalitaDefault { get; set; } = ModalitaEmissioneScontrino.DigitaleSmartConTagliandinoQR;
        
        /// <summary>
        /// URL base opzionale qualora il gestionale esponga un proprio portale web di visualizzazione scontrini.
        /// Se vuoto, viene utilizzato il link ufficiale restituito dalla piattaforma Scontrinosmart / RT.
        /// </summary>
        public string? BaseUrlPortaleCliente { get; set; }

        /// <summary>
        /// Dimensione del modulo QR Code per il tagliandino gestionale (range: 2 - 8, default: 3 per rotoli 80mm).
        /// </summary>
        public int DimensioneModuloQrCode { get; set; } = 3;

        /// <summary>
        /// Intestazione personalizzata da stampare sul tagliandino (es. nome locale o tipo servizio).
        /// </summary>
        public string IntestazioneTagliando { get; set; } = "PROMEMORIA D'ORDINE";
    }
}
```

---

## 3. Protocollo e Flusso Transazionale a Due Fasi

Nel caso in cui sia attiva la modalità `DigitaleSmartConTagliandinoQR`, il plugin deve orchestrare due richieste HTTP POST distinte verso l'endpoint `http://<IP_STAMPANTE>/cgi-bin/fpmate.cgi`.

### 3.1 Fase 1: Emissione Fiscale Digitale (`printerFiscalReceipt`)

La chiamata fiscale contiene tutti gli articoli, sconti e totali della vendita, preceduti dai comandi `directIO 1133` e `directIO 1132`.

#### Dettaglio Comandi `directIO`:

1. **`command="1133"` (SET DOCUMENT EMISSION MODE - H1=1; H2=133)**:
   * **Lunghezza campo `data`**: 6 caratteri numerici esatti:
     $$\text{data} = \mathbf{OP} \; (2) + \mathbf{DOC\_TYPES} \; (2) + \mathbf{VALIDITY} \; (2)$$
   * `OP`: Codice operatore a 2 cifre (`01` - `12`).
   * `DOC_TYPES`:
     * `00` = Solo cartaceo (*Paper only*).
     * `01` = **Solo digitale (*Digital only* - nessun avanzamento carta né taglio)**.
     * `02` = Cartaceo e digitale (*Paper and Digital*).
   * `VALIDITY`:
     * `01` = Persistente su tutte le vendite future.
     * `02` = **Valido solo per la transazione corrente (ripristina automaticamente `00` alla fine)**.
   * *Valore raccomandato*: `010102` (Operatore 01, Solo Digitale, Solo prossimo documento).

2. **`command="1132"` (SET CUSTOMER TYPE AND ID - H1=1; H2=132)**:
   * **Lunghezza campo `data`**: 260 caratteri esatti:
     $$\text{data} = \mathbf{OP} \; (2) + \mathbf{CUST\_TYPE} \; (2) + \mathbf{CUSTOMER\_ID} \; (256)$$
   * `OP`: Codice operatore a 2 cifre (`01`).
   * `CUST_TYPE`:
     * `00` = ID Registrato su piattaforma Scontrinosmart.
     * `01` = Indirizzo E-mail.
     * `03` = **Anonimo con UUID generato dal server Scontrinosmart**.
     * `05` = Anonimo con UUID locale generato dalla macchina.
   * `CUSTOMER_ID`: Stringa alfanumerica di 256 byte riempita con spazi a destra (`PadRight(256, ' ')`). Se si usa una modalità anonima (`03`), il campo è interamente composto da 256 spazi.

#### Esempio Payload XML Fase 1 (Richiesta POST):
```xml
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <printerFiscalReceipt>
      <!-- Predisposizione Scontrino Smart Paperless -->
      <directIO command="1133" data="010102" comment="Operator 01, Digital Only, Next Doc Only" />
      <directIO command="1132" data="0103                                                                                                                                                                                                                                                                " comment="Operator 01, Anonymous UUID, 256 spaces" />
      
      <!-- Corpo della Vendita Commerciale -->
      <beginFiscalReceipt operator="1" />
      <printRecItem operator="1" description="Menu Degustazione" quantity="2.000" unitPrice="25.00" department="1" justification="1" />
      <printRecItem operator="1" description="Calice Vino" quantity="2.000" unitPrice="5.00" department="1" justification="1" />
      <printRecTotal operator="1" description="Carta di Credito" payment="0.00" paymentType="2" index="1" justification="2" />
      <endFiscalReceipt operator="1" />
    </printerFiscalReceipt>
  </s:Body>
</s:Envelope>
```

#### Esempio Risposta Stampante Fase 1:
```xml
<response success="true" code="" status="2">
  <addInfo>
    <elementList>lastCommand,printerStatus,fiscalReceiptNumber,fiscalReceiptAmount,fiscalReceiptDate,fiscalReceiptTime,receiptISODateTime,zRepNumber,serialNumber</elementList>
    <lastCommand>74</lastCommand>
    <printerStatus>00010</printerStatus>
    <fiscalReceiptNumber>45</fiscalReceiptNumber>
    <fiscalReceiptAmount>60.00</fiscalReceiptAmount>
    <fiscalReceiptDate>29/11/2026</fiscalReceiptDate>
    <fiscalReceiptTime>13:45</fiscalReceiptTime>
    <receiptISODateTime>20261129T134500</receiptISODateTime>
    <zRepNumber>112</zRepNumber>
    <serialNumber>99IEC001234</serialNumber>
  </addInfo>
</response>
```

---

### 3.2 Composizione o Recupero del Link per il QR Code

Il QR Code può puntare a due tipologie di URL:

1. **URL Diretto Generato dal Gestionale (Consigliato per velocità)**:
   Se il gestionale pubblica le copie digitali sul proprio cloud o portale clienti:
   $$\text{URL} = \text{BaseUrl} + \text{"?sn="} + \text{serialNumber} + \text{"&z="} + \text{zRepNumber} + \text{"&n="} + \text{fiscalReceiptNumber} + \text{"&d="} + \text{receiptISODateTime}$$

2. **Interrogazione dell'UUID / URL via `directIO 9226`**:
   Se si vuole ottenere il link esatto registrato sul server Epson, si può inviare una query intermedia con il comando nativo `H1=9; H2=226` (`READ SPECIFIC E-RECEIPT STATUS`):
   * Stringa `data`: `TILL_ID(8)` + `Z_NUM(4)` + `DOC_NUM(4)` + `DATE(6: ddmmyy)` + `DOC_TYPE(2: 00)`.
   * La risposta restituisce l'UUID e la stringa URL memorizzata nella coda di trasmissione.

---

### 3.3 Fase 2: Stampa del Tagliandino Gestionale con QR Code (`printerNonFiscal`)

Il plugin riceve la conferma della Fase 1, compone il payload del documento non fiscale gestionale ed esegue la seconda chiamata HTTP POST.

#### Specifiche dei Tag Utilizzati:
* **`printerNonFiscal`**: elemento radice per documenti gestionali (non altera contatori fiscali, né registri IVA).
* **`printNormal`**:
  * `font="1"`: Carattere standard (46–48 colonne su carta 80mm).
  * `font="2"`: Carattere a doppia larghezza / enfatizzato (23–24 colonne, ideale per Numero Ordine).
  * `data`: Testo comprensivo del carattere di fine riga `\n`.
* **`printBarCode` (QR Code)**:
  * `codeType="QRCODE"`: Selezione codice matrice 2D.
  * `position="001"`: Centrato orizzontalmente sul rotolo.
  * `width="3"`: Scala dei moduli del QR code (range 2–8; 3 garantisce leggibilità ottimale con fotocamere smartphone).
  * `height="0"`: Non utilizzato per i codici QR.
  * `hRIPosition="0"`: Nessun testo HRI visibile sotto il codice.
  * `code`: Stringa dell'URL completo.

#### Esempio Payload XML Fase 2:
```xml
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <printerNonFiscal>
      <beginNonFiscal operator="1" />
      
      <!-- Intestazione Ordine e Banco -->
      <printNormal operator="1" font="1" data="------------------------------------------------\n" />
      <printNormal operator="1" font="2" data="             ORDINE N. 45               \n" />
      <printNormal operator="1" font="1" data="Tavolo: 12 - Sala Interna     Operatore: Cassa 1\n" />
      <printNormal operator="1" font="1" data="------------------------------------------------\n" />
      
      <!-- Riferimenti della Vendita Fiscale Dematerializzata -->
      <printNormal operator="1" font="1" data="Scontrino Commerciale Telematico Online\n" />
      <printNormal operator="1" font="1" data="RT: 99IEC001234   Chiusura Z: 0112   Doc: 0045\n" />
      <printNormal operator="1" font="1" data="Data/Ora: 29/11/2026 13:45\n" />
      <printNormal operator="1" font="2" data="TOTALE PAGATO:                     60.00 EUR\n" />
      <printNormal operator="1" font="1" data="------------------------------------------------\n" />
      <printNormal operator="1" font="1" data="    Inquadra il QR Code con il tuo smartphone   \n" />
      <printNormal operator="1" font="1" data="      per scaricare il documento fiscale:       \n" />
      
      <!-- QR Code di Reindirizzamento al Documento Fiscale -->
      <printBarCode 
          operator="1" 
          position="001" 
          width="3" 
          height="0" 
          hRIPosition="0" 
          hRIFont="A" 
          codeType="QRCODE" 
          code="https://gestionale-cloud.local/scontrino?sn=99IEC001234&amp;z=112&amp;n=45&amp;d=20261129" />
          
      <printNormal operator="1" font="1" data="\n" />
      <printNormal operator="1" font="1" data="    Documento non valido ai fini fiscali (RT)   \n" />
      <printNormal operator="1" font="1" data="------------------------------------------------\n" />
      
      <endNonFiscal operator="1" />
    </printerNonFiscal>
  </s:Body>
</s:Envelope>
```

---

## 4. Implementazione C# nel Plugin Gestionale

Di seguito viene riportata l'architettura dei componenti C# da integrare nella logica del plugin per gestire la sequenza transazionale in modo asincrono, sicuro e tipizzato.

### 4.1 Modello di Risultato Transazione Smart

```csharp
namespace Gestionale.Plugin.EpsonRt.Modelli
{
    public class EsitoTransazioneSmart
    {
        public bool FiscalizzazioneCompletata { get; set; }
        public bool TagliandoStampato { get; set; }
        
        // Metadati Fiscali estratti da addInfo
        public int NumeroDocumento { get; set; }
        public int NumeroChiusuraZ { get; set; }
        public decimal TotaleFiscalizzato { get; set; }
        public string MatricolaRt { get; set; } = string.Empty;
        public string DataOraIso { get; set; } = string.Empty;
        public string QrCodeUrlGenerato { get; set; } = string.Empty;
        
        public string? MessaggioErrore { get; set; }
    }
}
```

### 4.2 Servizio di Gestione Emissione (`SmartReceiptService`)

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Gestionale.Plugin.EpsonRt.Modelli;

namespace Gestionale.Plugin.EpsonRt.Servizi
{
    public class SmartReceiptService
    {
        private readonly HttpClient _httpClient;
        private readonly string _printerIp;
        private readonly ConfigurazioneSmartReceipt _config;

        public SmartReceiptService(string printerIp, ConfigurazioneSmartReceipt config, HttpClient? httpClient = null)
        {
            _printerIp = printerIp;
            _config = config;
            _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        }

        public async Task<EsitoTransazioneSmart> EseguiVenditaAsync(
            string numeroOrdineGestionale,
            List<ArticoloFiscale> articoli,
            PagamentoFiscale pagamento,
            string? emailCliente = null,
            ModalitaEmissioneScontrino? modalitaOverride = null)
        {
            var modalita = modalitaOverride ?? _config.ModalitaDefault;
            var esito = new EsitoTransazioneSmart();

            // 1. Costruzione del Payload Fiscale (Fase 1)
            string soapFiscale = CostruisciPayloadFiscale(articoli, pagamento, modalita, emailCliente);

            // 2. Invio alla Stampante RT
            string rispostaFiscaleXml;
            try
            {
                rispostaFiscaleXml = await InviaPostAsync(soapFiscale);
            }
            catch (Exception ex)
            {
                esito.FiscalizzazioneCompletata = false;
                esito.MessaggioErrore = $"Errore di rete durante la fiscalizzazione: {ex.Message}";
                return esito;
            }

            // 3. Parsing Esito Fiscale
            XDocument docFiscale = XDocument.Parse(rispostaFiscaleXml);
            var responseElem = docFiscale.Descendants("response").FirstOrDefault();
            bool success = string.Equals(responseElem?.Attribute("success")?.Value, "true", StringComparison.OrdinalIgnoreCase);

            if (!success)
            {
                string code = responseElem?.Attribute("code")?.Value ?? "UNKNOWN";
                string status = responseElem?.Attribute("status")?.Value ?? "0";
                esito.FiscalizzazioneCompletata = false;
                esito.MessaggioErrore = $"Rifiuto da RT: Code={code}, Status={status}";
                return esito;
            }

            // Estrazione metadati da addInfo
            var addInfo = responseElem?.Element("addInfo");
            esito.FiscalizzazioneCompletata = true;
            esito.NumeroDocumento = int.Parse(addInfo?.Element("fiscalReceiptNumber")?.Value ?? "0");
            esito.NumeroChiusuraZ = int.Parse(addInfo?.Element("zRepNumber")?.Value ?? "0");
            esito.MatricolaRt = addInfo?.Element("serialNumber")?.Value ?? string.Empty;
            esito.DataOraIso = addInfo?.Element("receiptISODateTime")?.Value ?? string.Empty;
            
            if (decimal.TryParse(addInfo?.Element("fiscalReceiptAmount")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amt))
                esito.TotaleFiscalizzato = amt;

            // Se la modalità non richiede il tagliandino QR, il processo termina qui
            if (modalita != ModalitaEmissioneScontrino.DigitaleSmartConTagliandinoQR)
            {
                esito.TagliandoStampato = false;
                return esito;
            }

            // 4. Generazione URL QR Code
            string urlScontrino = CostruisciUrlScontrino(esito);
            esito.QrCodeUrlGenerato = urlScontrino;

            // 5. Costruzione e Invio Tagliandino Gestionale (Fase 2)
            string soapTagliando = CostruisciPayloadTagliandino(numeroOrdineGestionale, esito, urlScontrino);
            try
            {
                string rispostaTagliandoXml = await InviaPostAsync(soapTagliando);
                XDocument docTagliando = XDocument.Parse(rispostaTagliandoXml);
                var respTagliandoElem = docTagliando.Descendants("response").FirstOrDefault();
                esito.TagliandoStampato = string.Equals(respTagliandoElem?.Attribute("success")?.Value, "true", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                // NOTA: La vendita fiscale è già andata a buon fine! L'errore riguarda solo la carta non fiscale.
                esito.TagliandoStampato = false;
                esito.MessaggioErrore = $"Documento fiscale registrato con successo, ma fallita stampa tagliandino: {ex.Message}";
            }

            return esito;
        }

        private string CostruisciPayloadFiscale(List<ArticoloFiscale> articoli, PagamentoFiscale pagamento, ModalitaEmissioneScontrino modalita, string? emailCliente)
        {
            var sb = new StringBuilder();

            // Predisposizione Comandi Smart Receipt se richiesto
            if (modalita == ModalitaEmissioneScontrino.SoloDigitaleSmart || modalita == ModalitaEmissioneScontrino.DigitaleSmartConTagliandinoQR)
            {
                // 1133: Op 01, Digital Only (01), Solo prossimo documento (02)
                sb.AppendLine("<directIO command=\"1133\" data=\"010102\" comment=\"Set Digital Only Mode\" />");

                // 1132: Gestione destinatario
                if (!string.IsNullOrWhiteSpace(emailCliente))
                {
                    string emailPadded = emailCliente.Trim().PadRight(256, ' ');
                    sb.AppendLine($"<directIO command=\"1132\" data=\"0101{emailPadded}\" comment=\"Customer Email\" />");
                }
                else
                {
                    string anonPadded = string.Empty.PadRight(256, ' ');
                    sb.AppendLine($"<directIO command=\"1132\" data=\"0103{anonPadded}\" comment=\"Anonymous UUID\" />");
                }
            }

            sb.AppendLine("<beginFiscalReceipt operator=\"1\" />");

            foreach (var art in articoli)
            {
                string qty = art.Quantita.ToString("0.000", CultureInfo.InvariantCulture);
                string price = art.PrezzoUnitario.ToString("0.00", CultureInfo.InvariantCulture);
                string desc = EscapeXml(art.Descrizione);
                sb.AppendLine($"<printRecItem operator=\"1\" description=\"{desc}\" quantity=\"{qty}\" unitPrice=\"{price}\" department=\"{art.Reparto}\" justification=\"1\" />");
            }

            string payAmount = pagamento.Importo.ToString("0.00", CultureInfo.InvariantCulture);
            sb.AppendLine($"<printRecTotal operator=\"1\" description=\"{EscapeXml(pagamento.Descrizione)}\" payment=\"{payAmount}\" paymentType=\"{pagamento.TipoPagamento}\" index=\"{pagamento.Indice}\" justification=\"2\" />");
            sb.AppendLine("<endFiscalReceipt operator=\"1\" />");

            return WrapSoap("printerFiscalReceipt", sb.ToString());
        }

        private string CostruisciPayloadTagliandino(string numeroOrdine, EsitoTransazioneSmart esito, string urlQr)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<beginNonFiscal operator=\"1\" />");
            sb.AppendLine("<printNormal operator=\"1\" font=\"1\" data=\"------------------------------------------------\\n\" />");
            sb.AppendLine($"<printNormal operator=\"1\" font=\"2\" data=\"             ORDINE N. {numeroOrdine}               \\n\" />");
            sb.AppendLine("<printNormal operator=\"1\" font=\"1\" data=\"------------------------------------------------\\n\" />");
            sb.AppendLine($"<printNormal operator=\"1\" font=\"1\" data=\"Doc. Comm. N: {esito.NumeroDocumento:D4}   Chiusura Z: {esito.NumeroChiusuraZ:D4}\\n\" />");
            sb.AppendLine($"<printNormal operator=\"1\" font=\"1\" data=\"Matricola RT: {esito.MatricolaRt}\\n\" />");
            sb.AppendLine($"<printNormal operator=\"1\" font=\"2\" data=\"TOTALE: {esito.TotaleFiscalizzato.ToString(\"N2\", CultureInfo.CurrentCulture)} EUR\\n\" />");
            sb.AppendLine("<printNormal operator=\"1\" font=\"1\" data=\"------------------------------------------------\\n\" />");
            sb.AppendLine("<printNormal operator=\"1\" font=\"1\" data=\"Inquadra per consultare lo scontrino fiscale:\\n\" />");
            
            // Inserimento QR Code
            string safeUrl = EscapeXml(urlQr);
            int modSize = _config.DimensioneModuloQrCode;
            sb.AppendLine($"<printBarCode operator=\"1\" position=\"001\" width=\"{modSize}\" height=\"0\" hRIPosition=\"0\" hRIFont=\"A\" codeType=\"QRCODE\" code=\"{safeUrl}\" />");
            
            sb.AppendLine("<printNormal operator=\"1\" font=\"1\" data=\"\\n\" />");
            sb.AppendLine("<printNormal operator=\"1\" font=\"1\" data=\"    Documento non valido ai fini fiscali (RT)   \\n\" />");
            sb.AppendLine("<printNormal operator=\"1\" font=\"1\" data=\"------------------------------------------------\\n\" />");
            sb.AppendLine("<endNonFiscal operator=\"1\" />");

            return WrapSoap("printerNonFiscal", sb.ToString());
        }

        private string CostruisciUrlScontrino(EsitoTransazioneSmart esito)
        {
            string baseUrl = string.IsNullOrWhiteSpace(_config.BaseUrlPortaleCliente) 
                ? "https://scontrino.gestionale.local/view" 
                : _config.BaseUrlPortaleCliente.TrimEnd('/');

            return $"{baseUrl}?sn={esito.MatricolaRt}&z={esito.NumeroChiusuraZ}&doc={esito.NumeroDocumento}&d={esito.DataOraIso}";
        }

        private async Task<string> InviaPostAsync(string soapXml)
        {
            string url = $"http://{_printerIp}/cgi-bin/fpmate.cgi?timeout=10000&reply_decimal_separator=.";
            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(soapXml, Encoding.UTF8, "text/xml")
            };

            using var resp = await _httpClient.SendAsync(req);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadAsStringAsync();
        }

        private static string WrapSoap(string rootTag, string content)
        {
            return $@"<?xml version=""1.0"" encoding=""utf-8""?>
<s:Envelope xmlns:s=""http://schemas.xmlsoap.org/soap/envelope/"">
  <s:Body>
    <{rootTag}>
      {content}
    </{rootTag}>
  </s:Body>
</s:Envelope>";
        }

        private static string EscapeXml(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            return input.Replace("&", "&amp;")
                        .Replace("<", "&lt;")
                        .Replace(">", "&gt;")
                        .Replace("\"", "&quot;")
                        .Replace("'", "&apos;");
        }
    }
}
```

---

## 5. Resilienza, Casi Limite e Gestione Errori

L'introduzione della modalità a due fasi richiede specifiche accortezze per garantire l'integrità dei dati fiscali e operativi:

### 5.1 Disaccoppiamento dello Stato Transazionale (Idempotenza Fiscale)
La regola fondamentale dell'integrazione è che **la fiscalizzazione (Fase 1) ha la precedenza assoluta**:
* Se la Fase 1 restituisce `success="true"`, la vendita **è fiscalmente conclusa** e memorizzata irreversibilmente nel DGFE. I metadati (`fiscalReceiptNumber`, `zRepNumber`, `serialNumber`) devono essere immediatamente salvati sul database del gestionale.
* Se la Fase 2 (stampa del tagliandino gestionale) fallisce (es. inceppamento carta o fine rotolo durante la stampa del QR), il gestionale **non deve ri-inviare la vendita fiscale**, altrimenti verrebbe generato un secondo scontrino con duplicazione dei ricavi e dell'IVA.
* In caso di errore sulla Fase 2, il gestionale deve registrare la vendita come completata e mostrare all'operatore un pulsante dedicato: *"Ristampa Tagliandino Ordine / QR"* che re-invia esclusivamente il blocco `<printerNonFiscal>`.

### 5.2 Compatibilità Modelli e Gestione Errore 18
I comandi `directIO 1132` e `directIO 1133` sono supportati su firmware nativo versione 8.xxx o superiore (modelli standard FP-81 II RT ed FP-90 III RT).
* Se il comando viene inviato su stampanti con larghezza carta a 58mm o firmware non compatibile, la stampante restituisce `PRINTER ERROR` con `status="18"` (*NON POSSIBILE*).
* Il plugin può intercettare questo errore e proporre all'utente il ripristino automatico tramite `<resetPrinter operator="1" />`, commutando automaticamente la modalità su `CartaceoStandard`.

### 5.3 Validità Monouso del Comando Digitale
Grazie al parametro `VALIDITY = 02` nel comando `1133`, la stampante applica la modalità digitale **unicamente allo scontrino corrente**. Se un operatore esegue successivamente un'operazione manuale dalla tastiera fisica della macchina o se il plugin emette una vendita standard, la stampante torna nativamente a stampare su carta senza richiedere ulteriori comandi di reset.
