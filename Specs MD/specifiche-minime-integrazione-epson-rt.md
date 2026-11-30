# Specifiche Tecniche di Integrazione Registratore Telematico Epson (LAN / ePOS-Print XML)

La presente guida tecnica definisce i requisiti architetturali, i modelli di estrazione dati e le specifiche di interfacciamento per lo sviluppo del plugin di collegamento tra software gestionale e registratori telematici (RT) Epson tramite rete locale (LAN).

Il documento è strutturato per consentire lo sviluppo del connettore software (ad esempio tramite SDK gestionale o plugin di cassa) e formalizza:
1. L'architettura di comunicazione di rete via HTTP/SOAP verso il web service integrato `fpmate.cgi`.
2. Le tabelle di configurazione per la mappatura indispensabile tra aliquote IVA gestionali e reparti della stampante, nonché tra metodi di pagamento interni e forme di pagamento fiscali dell'RT.
3. Il pilotaggio del display torretta cliente (sia contestuale alle righe scontrino sia per messaggi autonomi).
4. La centralizzazione della gestione dei template di stampa interamente a carico del software applicativo.
5. L'emissione delle fatture e di copie di cortesia come documenti gestionali non fiscali (`printerNonFiscal`).
6. Il flusso del documento commerciale di vendita, sconti, chiusure, resi merce, salvataggio dei metadati fiscali di ritorno e chiusure giornaliere Z.

---

## 1. Architettura di Comunicazione LAN ed Endpoint HTTP

L'integrazione su rete locale LAN sfrutta il server HTTP integrato a bordo del registratore telematico Epson e il servizio `fpmate.cgi`. Questo modulo software opera come parser ed esecutore di comandi XML inviati all'interno di buste SOAP standard.

### 1.1 Specifiche dell'Endpoint

* **Metodo HTTP**: `POST`
* **URL di Destinazione**: `http://<IP_STAMPANTE>/cgi-bin/fpmate.cgi?timeout=10000&reply_decimal_separator=.`
* **Porta**: `80` (HTTP standard predefinito) o `443` (HTTPS qualora sia attivo il certificato TLS a bordo macchina).
* **Parametri di Query String raccomandati**:
  * `timeout=10000`: imposta il timeout massimo del parser interno a 10 secondi.
  * `reply_decimal_separator=.`: impone al firmware di formattare tutti i valori numerici e monetari del blocco di risposta XML con il punto (`.`) come separatore decimale, garantendo uniformità di deserializzazione nel software gestionale.
* **Header HTTP obbligatori**:
  * `Content-Type: text/xml; charset=utf-8`
  * `SOAPAction: ""` (ammesso vuoto).

### 1.2 Busta di Incapsulamento SOAP

Ogni transazione inviata alla stampante deve essere incapsulata nella busta SOAP:

```xml
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <!-- Elemento Radice Documento: printerFiscalReceipt, printerNonFiscal, printerFiscalReport, printerCommand -->
  </s:Body>
</s:Envelope>
```

---

## 2. Tabelle di Configurazione e Mappatura (Gestionale <-> Stampante Fiscale)

Per consentire l'emissione corretta dei documenti commerciali senza errori fiscali o rigetti da parte del firmware, il software gestionale deve prevedere due tabelle di configurazione fondamentali: la mappatura delle aliquote IVA con i reparti fisici e la mappatura dei metodi di pagamento con le tipologie e gli indici gestiti dalla stampante.

### 2.1 Tabella di Mappatura Aliquote IVA Gestionale - Reparti RT

Sui registratori telematici Epson, il comando di vendita riga (`printRecItem`) non accetta direttamente la percentuale IVA numerica, ma richiede obbligatoriamente l'attributo `department` (da `1` a `99`). 

Ciascun reparto dell'RT è associato internamente a una specifica aliquota IVA attiva (gruppi IVA da 1 a 9) o a una Natura fiscale di esenzione/non imponibilità (gruppo 0 o gruppi da 10 a 18 per N1, N2, N3, N4, N5, N6, ecc.).

Il gestionale deve quindi mantenere una tabella di raccordo che colleghi ogni codice IVA interno al corrispondente numero di reparto della stampante:

| Codice IVA / Regime Gestionale | Aliquota / Natura Fiscale | Reparto Stampante (`department`) | Gruppo IVA RT Configurato | Note Normative e Operative |
| :--- | :--- | :--- | :--- | :--- |
| **IVA_22** | 22.00% | `1` | Gruppo IVA 1 | Aliquota ordinaria standard. |
| **IVA_10** | 10.00% | `2` | Gruppo IVA 2 | Aliquota ridotta (somministrazione, alimentari). |
| **IVA_05** | 5.00% | `3` | Gruppo IVA 3 | Aliquota super-ridotta. |
| **IVA_04** | 4.00% | `4` | Gruppo IVA 4 | Aliquota minima (editoria, generi prima necessità). |
| **ESENTE_N4** | Esente art. 10 (N4) | `10` | Gruppo Natura 0 / 14 | Operazioni esenti da imposta. |
| **NON_SOGG_N2** | Non soggetta art. 2 (N2) | `11` | Gruppo Natura 12 | Fuori campo IVA / non soggette. |
| **NON_IMP_N3** | Non imponibile art. 8 (N3) | `12` | Gruppo Natura 13 | Esportazioni e cessioni assimilabili. |

#### Regole Applicative per il Plugin Gestionale:
1. **Selezione Dinamica**: In fase di estrazione dell'articolo da scontrinare, il plugin legge il codice IVA della riga documentale e inserisce nel tag `<printRecItem department="..." />` il corrispondente intero configurato.
2. **Vincolo di Programmazione**: I reparti e le percentuali IVA sono memorizzati nella memoria della stampante tramite i comandi nativi `4-002` (Programmazione Reparto) e `4-005` (Programmazione Tabella IVA). Questa programmazione è ammessa solo a stato fiscale chiuso (`DayOpened = False`, dopo chiusura Z). Se il gestionale invia un codice reparto non programmato o disattivato, la stampante rigetta il comando con errore semantico `PRINTER ERROR`.

---

### 2.2 Tabella di Mappatura Pagamenti Gestionale - Pagamenti Stampante Fiscale

Al momento della chiusura del conto commerciale tramite il comando `<printRecTotal>`, la stampante richiede di specificare la forma di pagamento mediante due attributi:
* **`paymentType`**: macro-categoria di pagamento (intero da `0` a `6`).
* **`index`**: indice del totalizzatore specifico o sotto-tipologia.

Il database del software gestionale deve associare ciascun metodo di pagamento configurato (es. POS cassa, Bancomat, Carta Credito, Contanti, Assegno, Ticket Restaurant, Satispay, Bonifico, Credito) alla corretta combinazione `paymentType` + `index`:

| Metodo di Pagamento nel Gestionale | `paymentType` | `index` | Descrizione Tipica (`description`) | Riferimento Totalizzatore RT |
| :--- | :--- | :--- | :--- | :--- |
| **Contanti / Cassa** | `0` | `0` (o `1`) | `CONTANTI` | Totalizzatore Contanti standard. |
| **Assegno Bancario/Circolare** | `1` | `0` | `ASSEGNO` | Totalizzatore Assegni. |
| **Bancomat / POS Cassa Primaria** | `2` | `1` | `BANCOMAT` | Totalizzatore Pagamento Elettronico 1. |
| **Carta di Credito (Visa/Mastercard)**| `2` | `2` | `CARTA DI CREDITO` | Totalizzatore Pagamento Elettronico 2. |
| **App Digitali (Satispay, PayPal, ecc.)**| `2` | `3` | `PAGAMENTO DIGITALE`| Totalizzatore Pagamento Elettronico 3 (fino a 10). |
| **Ticket Restaurant / Buono Pasto (singolo)**| `3`| `1` | `TICKET PASTO` | Totalizzatore Buoni Pasto 1 (fino a 10). |
| **Ticket Multipli (Carnet di buoni)**| `4` | `N` | `TICKET MULTIPLI` | `index` indica il numero/quantità esatta di buoni. |
| **Non Riscosso (Credito generico)** | `5` | `0` | `NON RISCOSSO` | Beni e Servizi non riscossi (sostituisce vecchio credito). |
| **Non Riscosso (Segue Fattura)** | `5` | `3` | `SEGUE FATTURA` | Utilizzato solo quando segue emissione fattura differita. |
| **Sconto a Pagare / Buono Multiuso** | `6` | `1` | `BUONO MULTIUSO` | Riscatto voucher multiuso (non incide sul riscosso). |

#### Regole di Quadratura e Limiti dei Pagamenti:
* **Saldo Completo Immediato**: Se il documento viene pagato interamente con una sola modalità, impostare `payment="0"`. La stampante salda in automatico l'intero importo residuo.
* **Pagamenti Frazionati**: È consentito inviare una sequenza di più tag `<printRecTotal>` consecutivi per comporre pagamenti misti (es. 10.00 EUR Contanti + residuo con Bancomat). Quando la somma dei pagamenti raggiunge o supera il totale, il documento si considera chiuso.
* **Pagamenti Elettronici e Resto**: Il calcolo del resto (`RESTO`) è ammesso per legge solo con Contanti (`paymentType="0"`). Per i pagamenti elettronici (`paymentType="2"`), un importo superiore al totale residuo genera un blocco (`Error 21` / `PRINTER ERROR`).

---

## 3. Gestione Autonoma del Display Torretta Cliente

La stampante fiscale Epson gestisce il display cliente alfanumerico (generalmente a 2 righe per 20 caratteri) secondo due modalità operative:

### 3.1 Display Contestuale alla Vendita (Attributo `justification`)

Durante l'invio delle righe articolo (`printRecItem`), sconti (`printRecItemAdjustment`) o pagamenti (`printRecTotal`), la stampante aggiorna automaticamente il display visualizzando la descrizione e il prezzo:
* `justification="1"`: estrae e visualizza i **primi 20 caratteri** della descrizione.
* `justification="2"`: estrae e visualizza gli **ultimi 20 caratteri** della descrizione.

### 3.2 Display Indipendente e Asincrono (`displayText` e `clearText`)

Il gestionale può pilotare il display in modo del tutto indipendente dalla stampa del documento fiscale, ad esempio per mostrare messaggi di benvenuto, saluti, indicazioni promozionali o per cancellare lo schermo.

#### A. Invio di Messaggi al Display (`displayText`)
Il tag `<displayText>` accetta messaggi fino a un massimo di **40 caratteri** (corrispondenti alle 2 righe da 20 caratteri). Poiché il comando non supporta i caratteri di a capo (`\r` o `\n`), per distribuire il testo tra la prima e la seconda riga è necessario completare la prima riga con spazi fino a 20 caratteri.

```xml
<!-- Esempio messaggio indipendente: "BENVENUTI IN CASSA   CLIENTE ROSSI M." -->
<displayText operator="1" data="BENVENUTI IN CASSA  CLIENTE ROSSI M.    " />
```

#### B. Cancellazione del Display (`clearText`)
Per ripulire completamente il display e lasciarlo vuoto:
```xml
<clearText operator="1" />
```

#### C. Chiamata Standalone via `printerCommand`
Per aggiornare il display quando nessun documento commerciale è in corso di emissione:
```xml
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <printerCommand>
      <displayText operator="1" data="ARRIVEDERCI E GRAZIE PROSSIMO CLIENTE   " />
    </printerCommand>
  </s:Body>
</s:Envelope>
```

---

## 4. Architettura dei Template di Stampa: Centralizzazione lato Software Gestionale

Nell'architettura prevista per questa integrazione, **la stampante fiscale non governa alcun template grafico proprietario**. L'intero layout visivo, la formattazione dei testi e la sequenza degli elementi stampati sono governati centralmente dalla logica applicativa del software gestionale.

### 4.1 Principio di Sovranità Applicativa
* **Fatture e Ricevute di Cortesia**: L'impaginazione completa (intestazioni, dati anagrafici, dettaglio prodotti, aliquote riepilogative e note legali) viene costruita e formattata riga per riga dal gestionale tramite stringhe inviate con il comando `printNormal` all'interno del flusso gestionale non fiscale (`printerNonFiscal`).
* **Documenti Commerciali (Scontrini)**: La stampante gestisce autonomamente il calcolo dei totali fiscali obbligatori per legge (totale dovuto, riepilogo IVA lordo, matricola RT, data/ora e loghi fiscali obbligatori). Tuttavia, la sequenza delle voci vendute, le diciture descrittive, i testi aggiuntivi promozionali di testata o di chiusura (`printRecMessage`) e l'apertura del cassetto sono rigorosamente pilotati dal gestionale.

### 4.2 Formattazione Testo e Font Disponibili

Nei comandi di stampa riga gestionale (`printNormal`) e messaggi di cortesia (`printRecMessage`), il gestionale può impostare l'attributo `font` per enfatizzare titoli o sezioni:

| Valore Attributo `font` | Tipologia Carattere | Colonne per Riga (Carta 80mm) | Utilizzo Tipico nel Template Gestionale |
| :--- | :--- | :--- | :--- |
| `font="1"` | **Normale** | 46 - 48 colonne | Righe descrittive articoli, anagrafica, note legali. |
| `font="2"` | **Grassetto** | 46 - 48 colonne | Intestazioni di colonna, subtotali di riga. |
| `font="3"` | **Doppia Altezza** | 46 - 48 colonne | Titolo del documento gestionale, riepiloghi. |
| `font="4"` | **Grassetto + Doppia Altezza** | 46 - 48 colonne | **TOTALE DOCUMENTO**, avvisi critici a cliente. |

---

## 5. Mappatura Flussi di Vendita: Documento Commerciale (`printerFiscalReceipt`)

Di seguito viene riepilogata la sequenza XML completa per l'emissione di uno scontrino commerciale ordinario.

```xml
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <printerFiscalReceipt>
      <!-- Messaggio di cortesia su display a inizio cassa -->
      <displayText operator="1" data="SERVIZIO CASSA 01   BUONGIORNO          " />

      <!-- Messaggi di testata personalizzati (opzionali) -->
      <printRecMessage operator="1" messageType="1" index="1" font="2" message="SUPERMERCATO MODERNO SRL" />

      <!-- 1. Apertura Documento Commerciale -->
      <beginFiscalReceipt operator="1" />

      <!-- 2. Dati Cliente / Lotteria degli Scontrini (opzionale) -->
      <printRecLotteryID operator="1" code="ABC12345" />

      <!-- 3. Righe Articolo (Descrizione max 38 char, quantita da 0.001 a 9999.999) -->
      <printRecItem operator="1" description="Prodotto Alimentare A" quantity="2.000" unitPrice="4.50" department="1" justification="1" />
      <printRecItem operator="1" description="Servizio di Consegna" quantity="1.000" unitPrice="15.00" department="2" justification="1" />

      <!-- 4. Sconto su Singolo Articolo (applicato all'ultima vendita o reparto) -->
      <printRecItemAdjustment operator="1" description="Sconto Fedelta" adjustmentType="0" amount="2.00" justification="2" />

      <!-- 5. Sconto Globale su Subtotale (ripartito proporzionalmente su tutti i reparti) -->
      <printRecSubtotalAdjustment operator="1" description="Sconto Subtotale Coupon" adjustmentType="1" amount="5.00" justification="2" />

      <!-- 6. Apertura cassetto e Pagamento -->
      <openDrawer operator="1" />
      <printRecTotal operator="1" description="Bancomat POS" payment="0.00" paymentType="2" index="1" justification="2" />

      <!-- 7. Chiusura Documento Commerciale -->
      <endFiscalReceipt operator="1" />
    </printerFiscalReceipt>
  </s:Body>
</s:Envelope>
```

---

## 6. Gestione della Fattura e Documenti Gestionali come Ricevute Non Fiscali (`printerNonFiscal`)

Le fatture vengono trasmesse via SDI e non devono intaccare i totalizzatori fiscali dei corrispettivi dell'RT. La stampante viene impiegata come generatore di copie di cortesia gestionali tramite il contenitore `<printerNonFiscal>`.

### 6.1 Struttura Completa del Documento Gestionale

```xml
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <printerNonFiscal>
      <beginNonFiscal operator="1" />
      
      <!-- Intestazione gestita interamente dal software -->
      <printNormal operator="1" font="2" text="================================================\n" />
      <printNormal operator="1" font="4" text="       COPIA CORTESIA FATTURA ELETTRONICA       \n" />
      <printNormal operator="1" font="1" text=" Documento privo di valenza fiscale art.21 DPR 633 \n" />
      <printNormal operator="1" font="2" text="================================================\n" />
      
      <!-- Dati Intestatario e Fattura -->
      <printNormal operator="1" font="1" text="Fattura N: 2026/FT00098       Data: 27/11/2026  \n" />
      <printNormal operator="1" font="1" text="Cliente: Azienda Esempio SpA                    \n" />
      <printNormal operator="1" font="1" text="P.IVA/CF: 09876543210        Cod. SDI: M5UXCR1  \n" />
      <printNormal operator="1" font="1" text="------------------------------------------------\n" />
      
      <!-- Corpo del documento generato dal template del gestionale -->
      <printNormal operator="1" font="1" text="Descrizione                 Qta    Prezzo   Tot.\n" />
      <printNormal operator="1" font="1" text="Consulenza Software LAN      1 x   100.00 100.00\n" />
      <printNormal operator="1" font="1" text="Plugin Cassa RT Epson        1 x   250.00 250.00\n" />
      <printNormal operator="1" font="1" text="------------------------------------------------\n" />
      
      <!-- Totali e Riepilogo IVA elaborati dal gestionale -->
      <printNormal operator="1" font="1" text="Imponibile: 350.00 EUR  -  IVA 22%: 77.00 EUR   \n" />
      <printNormal operator="1" font="4" text="TOTALE FATTURA:                      427.00 EUR \n" />
      <printNormal operator="1" font="1" text="Pagamento: Rimessa Diretta / Bonifico Bancario  \n" />
      <printNormal operator="1" font="2" text="================================================\n" />
      
      <endNonFiscal operator="1" />
    </printerNonFiscal>
  </s:Body>
</s:Envelope>
```

---

## 7. Gestione Resi Merce e Annulli

La normativa fiscale per i Registratori Telematici impone che i resi merce e gli annulli contengano i dati esatti del documento commerciale originario.

### 7.1 Reso Merce (`printRecItemRefund`)

Il comando richiede l'indicazione dei 4 metadati storici del documento di acquisto:
* `zRepNumber`: progressivo della chiusura Z originaria (4 cifre).
* `fiscalReceiptNumber`: numero scontrino originario (4 cifre).
* `fiscalReceiptDate`: data di emissione originaria (`ddmmyyyy`).
* `serialNumber`: matricola dell'RT emittente (11 caratteri) oppure `"POS"` / `"VR"` / `"ND"`.

```xml
<printRecItemRefund 
    operator="1" 
    description="Reso Articolo Difettoso" 
    quantity="1.000" 
    unitPrice="45.00" 
    department="1" 
    zRepNumber="0085" 
    fiscalReceiptNumber="0014" 
    fiscalReceiptDate="25112026" 
    serialNumber="99IEC001234" 
    justification="1" />
```

---

## 8. Dati di Ritorno della Stampante da Persistere nel Gestionale

Al termine di `<printerFiscalReceipt>`, la stampante restituisce un XML con il blocco `<addInfo>`. Il gestionale deve estrarre e memorizzare questi campi per fini contabili, verifiche di cassa e futuri resi automatici.

| Elemento XML | Tipo / Formato | Descrizione | Destinazione DB Gestionale |
| :--- | :--- | :--- | :--- |
| **`fiscalReceiptNumber`** | Intero (es. `142`) | Numero progressivo giornaliero dello scontrino. | ID univoco scontrino del giorno. |
| **`zRepNumber`** | Intero (es. `85`) | Numero progressivo della chiusura fiscale Z corrente. | Numero Chiusura Z di riferimento. |
| **`fiscalReceiptAmount`** | Decimale (es. `22.00`) | Totale complessivo effettivamente fiscalizzato. | Quadratura importo totale scontrino. |
| **`receiptISODateTime`** | String ISO (`2026-11-27T15:30:00`) | Data e ora ufficiali dell'RT. | Timestamp ufficiale fiscale. |
| **`serialNumber`** | String 11 char (es. `99IEC004512`) | Numero di matricola del Registratore Telematico. | Identificativo matricola cassa fisica. |
| **`printerStatus`** | String 5 cifre (es. `00010`) | Stato complessivo dei sensori della stampante. | Diagnostica hardware e log eventi. |

### 8.1 Quadrupla Fiscale di Riferimento

Il database del gestionale deve memorizzare in corrispondenza di ciascun documento fiscalizzato la seguente chiave di audit:

$$\text{Chiave Fiscale Scontrino} = \langle \text{serialNumber}, \text{zRepNumber}, \text{fiscalReceiptNumber}, \text{receiptISODateTime} \rangle$$

---

## 9. Chiusura Fiscale Giornaliera (Report Z)

A fine turno cassa o a fine giornata lavorativa, il software invia il comando di chiusura fiscale Z tramite l'elemento `<printerFiscalReport>`. Questo comando sigilla la giornata, azzera il progressivo giornaliero degli scontrini, incrementa `zRepNumber` e avvia la trasmissione telematica dei corrispettivi all'Agenzia delle Entrate.

```xml
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <printerFiscalReport>
      <displayText operator="1" data="CHIUSURA GIORNALIERAIN CORSO ATTENDERE..." />
      <printZReport operator="1" timeout="30000" />
    </printerFiscalReport>
  </s:Body>
</s:Envelope>
```

---

## 10. Gestione Errori, Codici ASB e Strategie di Resilienza

L'interfacciamento LAN deve verificare sempre l'attributo `success` nel nodo `<response>`:

### 10.1 Tabella degli Errori Principali

| Codice Errore (`code`) | Causa Tipica | Azione Richiesta dal Plugin Gestionale |
| :--- | :--- | :--- |
| **`EPTR_REC_EMPTY`** | Carta esaurita nel rotolo cassa. | Allertare l'operatore per l'inserimento rotolo carta e ripetere la trasmissione. |
| **`EPTR_COVER_OPEN`** | Coperchio vano rotolo aperto. | Richiedere la chiusura fisica del coperchio. |
| **`PRINTER ERROR`** | Violazione di vincoli fiscali (es. reparto inesistente, importo sconti superiore al valore merce, quantità a zero). | Verificare la congruenza dei dati generati a monte dalla tabella di mappatura IVA. |
| **`FP_NO_ANSWER`** | Timeout di risposta della stampante su rete locale. | Verificare l'accensione dell'apparato e il corretto instradamento IP di rete. |

### 10.2 Procedura di Reset e Sblocco Macchina (`resetPrinter`)

In caso di anomalia o interruzione anomala di una transazione, il gestionale può forzare il ripristino della stampante allo stato di pronto (`STATO REGISTRAZIONE`) tramite:

```xml
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <printerCommand>
      <resetPrinter operator="1" />
    </printerCommand>
  </s:Body>
</s:Envelope>
```
