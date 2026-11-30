ePOS Fiscal Print Solution
Development Guide

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
Notes
(1) All rights reserved.
(2) Reproduction of any part of this documentation by any means is prohibited, in whatever
form, without explicit written permission from Epson.
(3) The contents of this documentation are subject to change without notice.
(4) Comments and notification of any mistakes in this documentation are gratefully accepted.
(5) This software cannot be used with other equipment that the specified.
(6) EPSON will not be responsible for any consequences resulting from the use of any
information in this documentation.
Trademarks
(1) EPSON® and ESC/POS® are registered trademarks of SEIKO EPSON CORPORATION.
(2) Other product and company names used herein are for identification purposes only and
may be trademarks or registered trademarks of their respective companies.
(3) Other trademarks and trade names are those of their respective owners.
Copyright © 2023 SEIKO EPSON CORPORATION
Copyright © 2023 Epson Italia S.p.A.
Epson Italia S.p.A.
Via Margherita Viganò De Vizzi, n. 93/95
20092 Cinisello Balsamo (MI)
Italy
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 2 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
REVISION HISTORY
Rev Sheet Comment Date Author
Previous revisions available on request
queryContentByDate and queryContentByNumbers line
limits updated.
setDate year updated. Can be either 2 or 4 digits long.
query string timeout field updated.
directIO timeout attribute added.
P Various 20/12/2016 P. Barnett
printerCommands file type added.
EFT POS ERROR message added to error table.
authorizeSales response added.
Automatic Programming chapter added.
Added FP NO ANSWER NETWORK error.
Added RT status request (new attribute).
Added commercial refund document and commercial
Q Various void document. 13/03/2018 P. Barnett
Added RT examples.
Document updated throughout.
Updated commercial refund and void documents.
R Various Updated queryPrinterStatus. 29/03/2019 P. Barnett
Updated and expanded examples.
Corrected printerCommands encapsulation in 3.6
S Various Commands Structure chapter. 23/09/2020 P. Barnett
Updated examples.
Fiscal receipt references renamed to commercial
document (old scontrino fiscale term)
Administrative document and non-fiscal receipt
references renamed to Management document (old
scontrino non-fiscale term).
Removed free invoice as no longer supported.
Added Native Command Cross Reference chapter.
Added new examples including login.
T All Added the following commands: 05/07/2021 P. Barnett
• EFTPOSDailyClosure
• EFTPOSGetCurrentTotal
• printRecLotteryID
• printRecRefundAdjustment
• rebootWebServer
Added modifiers (deposit, free of charge and single-use
voucher).
Document updated throughout.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 3 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
Added personal tax code (codice fiscale) E-Receipt, and
EFT-POS online examples.
Added setLogo horizontal alignment note.
Added getSerialNumber tag.
Added note that fiscalReceiptAmount is now supported
in automatic Commercial Void documents.
Updated "fpmate.cgi Service" chapter and added
"Query String Parameters" chapter.
Added POS, VR and ND refund/void types.
Added new extended UTF-8 characters.
Updated printerFiscalReceipt response to include
serialNumber and receiptISODateTime.
Updated printerFiscalReport response to include
U All 01/12/2023 P. Barnett
serialNumber.
Updated printRecVoid in case of JavaPOS mode.
Added new authMode, username and password
arguments to fiscalprint.js send argument.
Updated 7.1 Practical Usage chapter with new
arguments.
Added dataType 6 (electronic payments).
Added zRepNumber RT Server note.
Added Data Matrix codes to printBarCode
(codeType = 95).
Added notes on special AAAAAAAA deferred lottery
code.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 4 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
Index
1 Overview .................................................................................................................. 9
1.1 Description ......................................................................................................... 9
1.2 List of Related Documents ................................................................................... 9
1.3 Abbreviations ...................................................................................................... 9
1.4 Structure .......................................................................................................... 10
1.4.1 fpmate.cgi Service ...................................................................................... 10
1.4.2 Fiscal ePOS-Print XML ................................................................................. 10
1.4.3 Fiscal ePOS-Print API .................................................................................. 10
1.5 Typical Topologies ............................................................................................ 11
1.5.1 Web Application ......................................................................................... 11
1.5.2 Desktop Application .................................................................................... 11
2 fpmate.cgi Service ................................................................................................... 12
2.1 Features ........................................................................................................... 12
2.2 Specification ..................................................................................................... 13
2.2.1 The Basic End Point Address ....................................................................... 13
2.2.2 Query String Parameters ............................................................................. 13
2.2.3 Request Message Format ............................................................................ 15
2.2.4 Response Message Format .......................................................................... 15
3 Fiscal ePOS-Print XML .............................................................................................. 16
3.1 XML Hierarchy .................................................................................................. 17
3.2 Commercial Document Structure ........................................................................ 19
3.3 Management Document Structure ...................................................................... 19
3.4 Report Structure ............................................................................................... 19
3.5 Command Structure .......................................................................................... 20
3.6 Commands Structure ......................................................................................... 20
3.7 Fiscal Document Structure ................................................................................. 20
3.8 Box Office Ticket Structure ................................................................................ 21
3.9 Configuration Structure ..................................................................................... 21
3.10 ePOS-Print Structure (for TM printer only) .......................................................... 21
3.11 Response Structure ........................................................................................... 22
3.12 Malformed Structures ........................................................................................ 22
3.13 Printer Anomalies .............................................................................................. 22
4 Fiscal ePOS-Print XML Details (Configuration) ............................................................ 23
4.1 FpMateConfiguration ......................................................................................... 23
4.1.1 Root Elements ............................................................................................ 23
4.1.2 Sub-elements ............................................................................................. 24
4.1.2.1 addDevice ........................................................................................... 24
4.1.2.2 readDevices ........................................................................................ 24
4.1.2.3 readVersion ......................................................................................... 25
4.1.3 Adding Devices Example ............................................................................. 25
5 Fiscal ePOS-Print XML Details (Printer Documents and Commands) ............................ 26
5.1 Description ....................................................................................................... 26
5.2 Common Attributes ........................................................................................... 27
5.3 Common Sub-elements ..................................................................................... 28
5.3.1 openDrawer ............................................................................................... 28
5.3.2 directIO ..................................................................................................... 29
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 5 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.3.3 clearText ................................................................................................... 29
5.3.4 displayText ................................................................................................ 30
5.4 printerFiscalReceipt ........................................................................................... 31
5.4.1 Commercial Document Response File .......................................................... 32
5.4.2 printRecItem – Sale Items .......................................................................... 33
5.4.3 printRecItemVoid – Cancel Sale Items ......................................................... 33
5.4.4 printRecItemAdjustment ............................................................................. 34
5.4.5 printRecItemAdjustmentVoid ....................................................................... 34
5.4.6 printRecMessage ........................................................................................ 35
5.4.7 printRecRefund .......................................................................................... 36
5.4.8 printRecRefundAdjustment ......................................................................... 36
5.4.9 printRecRefundVoid .................................................................................... 36
5.4.10 printRecLotteryID ....................................................................................... 37
5.4.11 printRecSubtotal......................................................................................... 37
5.4.12 printRecSubtotalAdjustment ........................................................................ 38
5.4.13 printRecSubtotalAdjustVoid ......................................................................... 38
5.4.14 printRecTotal ............................................................................................. 39
5.4.15 printGraphicCoupon .................................................................................... 40
5.4.16 printBarCode .............................................................................................. 41
5.5 Commercial Refund Document (Documento di Reso) ........................................... 44
5.5.1 Commercial Refund Document Response File ............................................... 44
5.5.2 Opening a Commercial Refund Document .................................................... 44
5.5.3 Closing a Commercial Refund Document ...................................................... 44
5.6 Commercial Void Document (Documento di Annullo) ........................................... 45
5.6.1 Commercial Void Document Response File ................................................... 45
5.6.2 Opening or Automatically Voiding a Commercial Void Document ................... 45
5.6.3 Closing a Commercial Void Document (non-automatic only) .......................... 46
5.7 printerNonFiscal ................................................................................................ 47
5.7.1 Management Document Response File ......................................................... 47
5.7.2 printBarCode .............................................................................................. 48
5.7.3 printGraphicCoupon .................................................................................... 48
5.7.4 printNormal ............................................................................................... 48
5.7.5 printRecMessage ........................................................................................ 48
5.7.6 setLogo ..................................................................................................... 49
5.8 printerFiscalReport ............................................................................................ 51
5.8.1 Report Response File .................................................................................. 51
5.8.2 Report Request Types ................................................................................ 52
5.9 printerCommand ............................................................................................... 53
5.9.1 Command Response File ............................................................................. 54
5.9.2 authorizeSales ............................................................................................ 54
5.9.3 beginTraining (MF mode only) .................................................................... 54
5.9.4 EFTPOSDailyClosure ................................................................................... 55
5.9.5 EFTPOSGetCurrentTotal .............................................................................. 56
5.9.6 endTraining (MF mode only) ....................................................................... 57
5.9.7 getDate ..................................................................................................... 57
5.9.8 getSerialNumber ........................................................................................ 57
5.9.9 printContentByDate .................................................................................... 58
5.9.10 printContentByNumbers .............................................................................. 59
5.9.11 printDuplicateReceipt.................................................................................. 59
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 6 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.9.12 printRecCash .............................................................................................. 59
5.9.13 printRecVoid .............................................................................................. 60
5.9.14 queryContentByDate .................................................................................. 60
5.9.15 queryContentByNumbers ............................................................................ 61
5.9.16 queryPrinterStatus ...................................................................................... 61
5.9.17 rebootWebServer ....................................................................................... 62
5.9.18 resetPrinter ................................................................................................ 63
5.9.19 setDate ...................................................................................................... 63
5.9.20 setLogo ..................................................................................................... 63
5.10 printerCommands ............................................................................................. 64
5.11 printerFiscalDocument ....................................................................................... 65
5.11.1 Fiscal Document Response File .................................................................... 66
5.11.2 Document Types ........................................................................................ 67
5.11.3 Direct Invoice Sub-Elements ....................................................................... 67
5.11.4 beginFiscalDocument .................................................................................. 67
5.11.5 printRecMessage ........................................................................................ 68
5.11.6 printBarCode .............................................................................................. 68
5.11.7 endFiscalDocument .................................................................................... 69
5.11.8 Important Prerequisites .............................................................................. 69
5.12 printerTicket ..................................................................................................... 70
5.12.1 Ticket Response File ................................................................................... 71
5.12.2 enterTicket ................................................................................................ 71
5.12.3 beginTicket ................................................................................................ 71
5.12.4 printTicket ................................................................................................. 72
5.12.5 printTicketVoid ........................................................................................... 72
5.12.6 printBarCode .............................................................................................. 72
5.12.7 endTicket ................................................................................................... 72
5.12.8 exitTicket ................................................................................................... 73
5.13 ePOS-Print (for TM printers only) ....................................................................... 73
5.14 Aliases for Backward Compatibility ..................................................................... 74
6 Details of Fiscal ePOS-Print XML (Responses and Errors) ............................................ 76
6.1 Description ....................................................................................................... 76
6.2 Success, Code and Status Cross Reference Table ................................................ 77
6.3 printerStatus and fpStatus ................................................................................. 78
6.4 Parsing Errors ................................................................................................... 78
6.5 Command Errors ............................................................................................... 79
6.6 Incomplete or empty files .................................................................................. 79
6.7 Secondary Printer Errors .................................................................................... 79
6.8 fpmate.cgi Service Timeout ............................................................................... 79
6.9 XMLHTTP Request Timeouts .............................................................................. 80
6.10 Responses when Printer Offline ......................................................................... 80
6.11 Printer Power Supply Interruption ...................................................................... 81
7 Fiscal-ePOS-Print API ............................................................................................... 82
7.1 Practical Usage ................................................................................................. 83
8 UTF-8 Encoding and Character Escaping ................................................................... 85
9 Automatic Programming ........................................................................................... 86
9.1 printerFiscalReceipt, printerNonFiscal, printerFiscalReport and printerFiscalDocument
File Types ................................................................................................................... 86
9.2 printerCommand and printerCommands File Type ............................................... 86
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 7 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
9.3 printerTicket ..................................................................................................... 86
10 Native Command Cross Reference ......................................................................... 87
11 XML Examples ...................................................................................................... 89
11.1 Commercial Document ...................................................................................... 89
11.2 Commercial Document with Lottery Code ........................................................... 89
11.3 Commercial Document with Personal Tax Code (Codice Fiscale) .......................... 90
11.4 Commercial Document with Deposit Deduction (Acconto) .................................... 90
11.5 Commercial Document with Free of Charge Deduction (Omaggio)........................ 90
11.6 Commercial Document with Single-use Voucher (Buono Monouso) ....................... 90
11.7 E-Receipt (Scontrinosmart) Commercial Document.............................................. 91
11.8 EFT-POS Online Payment and Commercial Document .......................................... 91
11.9 Z Report (Daily Closure) .................................................................................... 91
11.10 Management Document with Bar Codes .......................................................... 92
11.11 Direct IO Command ....................................................................................... 92
11.12 Commercial Document with Graphic Coupon ................................................... 92
11.13 Management Document with Bar Codes .......................................................... 93
11.14 Management Document with Graphic Coupon ................................................. 93
11.15 Fiscal Document Invoice) Based on Last Commercial Document ....................... 93
11.16 Direct Fiscal Document (Invoice) .................................................................... 94
11.17 printContentByDate – Must be Logged in ........................................................ 94
11.18 printContentByNumbers – Must be Logged in .................................................. 94
11.19 queryContentByDate – Must be Logged in ....................................................... 94
11.20 queryContentByNumbers – Must be Logged in ................................................ 94
11.21 Printer Basic Status Query .............................................................................. 94
11.22 Printer RT Status Query ................................................................................. 94
11.23 Display Text Message .................................................................................... 95
11.24 Non-fiscal ePOS-print (for TM printers only) .................................................... 95
11.25 setLogo in Management Document ................................................................. 95
11.26 setLogo with printerCommand ........................................................................ 95
11.27 RT Query Document Status ............................................................................ 95
11.28 RT Commercial Refund Document .................................................................. 96
11.29 RT Commercial Void Document (Automatic Voiding) ........................................ 96
11.30 RT Commercial Void Document (Manual Voiding) ............................................ 96
11.31 Login ............................................................................................................ 96
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 8 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
1 Overview
1.1 Description
The aim of this manual is to provide information to software designers who want to interface
Epson fiscal and non-fiscal TM printers (latterly via a fiscal printer) using the fiscal ePOS-Print
solution.
1.2 List of Related Documents
• Epson FP Manuale Operatore.
• Active X / OCX user manual.
• Communication Protocol.
• Protocollo di Comunicazione NDA Biglietteria.
• Intelligent Printer Printing System ePOS-Print Technical Data.
• Gestione Fatture.
• FP Gestione Logo.
• Fiscal Printer Intelligent Features Guide.
1.3 Abbreviations
• DGFE: Old Italian acronym for EJ.
• EJ: Electronic Journal.
In Italy, was known as the Dispositivo Giornale di Fondo Elettronico (DGFE) but now is
known as the Memoria Permanente di Dettaglio (MPD).
• FP: Fiscal Printer.
In Italy, known as a Registratore Telematico (RT).
• MF: Misuratore Fiscale (obsolete term) or Memoria Fiscale (Fiscal Memory).
• MPD: New Italian acronym for EJ.
• MPR: New Italian acronym for Memoria Fiscale (Fiscal Memory).
• RT: Registratore Telematico (Telematic fiscal printer).
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 9 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
1.4 Structure
The Fiscal ePOS-Print solution consists of three components:
• fpmate.cgi service.
• Fiscal-ePOS-Print XML.
• Fiscal ePOS-Print API.
1.4.1 fpmate.cgi Service
The service is essentially an XML parser which resides inside fiscal printers that reads and
interprets fiscal ePOS-Print XML for document emission, reporting, configuration and reading.
1.4.2 Fiscal ePOS-Print XML
This encompasses the XML command system that defines the main fiscal printer functions in XML.
All XML elements and attributes are described in this document.
1.4.3 Fiscal ePOS-Print API
The API is a basic application programming interface that forwards requests to the fiscal ePOS-
Print service by means of client-side JavaScript code.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 10 of 96
01/12/2023

| Epson Italia Spa         |     | Development Guide  | FP 000 055 EN Rev. U  |     |
| ------------------------ | --- | ------------------ | --------------------- | --- |
| 1.5  Typical Topologies  |     |                    |                       |     |

| 1.5.1  | Web Application  |     |     |     |
| ------ | ---------------- | --- | --- | --- |

Web server

Can be an Internet web server,

an Intranet web server or
the  web server on the fiscal printer itself
|     |     |     |     |     |
| --- | --- | --- | --- | --- |

|   Web browser  |     |     |     |     |
| -------------- | --- | --- | --- | --- |
|                |     |     |     |     |
|   WEB page     |     |     |     |     |

(HTML, CSS, JavaScript)

Fiscal printer

|     |     | Fiscal ePOS-Print XML  |     |     |
| --- | --- | ---------------------- | --- | --- |

  Fiscal ePOS-Print
fpmate.cgi
|     | API  |     |     |     |
| --- | ---- | --- | --- | --- |

| 1.5.2  | Desktop Application  |     |     |     |
| ------ | -------------------- | --- | --- | --- |

Desktop application
|     |     |     | Fiscal printer  |     |
| --- | --- | --- | --------------- | --- |

|             |     | Fiscal ePOS-Print XML  |     |     |
| ----------- | --- | ---------------------- | --- | --- |
|   SOAP API  |     |                        |     |     |
fpmate.cgi
|             | XML API  |     |     |     |
| ----------- | -------- | --- | --- | --- |
| Schema XSD  |          |     |     |     |

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 11 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
2 fpmate.cgi Service
2.1 Features
The fpmate.cgi service is an XML web service incorporated into the fiscal printer that uses fiscal
ePOS-Print XML for document emission, reporting, configuration and reading. When a document
request is sent from a host to the fpmate.cgi service via SOAP/HTTP, it processes the document and
afterwards sends back a response document. Requests can originate from various devices and
operating systems that support communication via SOAP/HTTP. HTTPS is also supported. The key
features and benefits are:
• Installation of drivers and plug-ins is not required.
• No PCs or servers are required.
• Adds fiscal printer functionality to public and private clouds.
• Uses TM printer built-in fonts.
• Manages fiscal printers.
• Manages TM printers via fiscal printers.
• Supports "Server Direct Print" and "Remote Request" Job functions.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 12 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
2.2 Specification
2.2.1 The Basic End Point Address
The URL format is as follows:
• http://[host]/cgi-bin/fpmate.cgi or
• https://[host]/cgi-bin/fpmate.cgi
[host] specifies the IP address or domain name of the fiscal printer where the fpmate.cgi service
resides. Query string parameters such as a timeout value can be added. Please see the following
chapter.
2.2.2 Query String Parameters
The following query string parameters are supported:
• Timeout.
• devID.
• directio_no_status.
• reply_decimal_separator.
Names are case sensitive. Query string parameters are appended in the usual manner. For
example:
http://[host]/cgi-bin/fpmate.cgi?timeout=[timeout]
They can be combined. For example:
http://[host]/cgi-bin/fpmate.cgi?devid=[device ID]&timeout=[timeout]
Bad or wrong case parameter names are ignored. For example:
• DEVID/devID/DEV££ID/TIMEOUT.
timeout=[timeout]
The optional timeout field can be used with:
• authorizeSales EFT-POS payment command. Default 30 seconds.
• directIO calls. Default six seconds.
• printRecMessage. Default eight seconds.
• Secondary printer management.
• To indicate the timeout to use when the fpmate.cgi service begins communication with
the fiscal firmware. Default 10 seconds.
The value is expressed in milliseconds. The alternative timeout attribute if present in the XML
payload overrides the query string setting in some cases. When the specified timeout period
elapses, the operation is cancelled. However, XML lines beforehand may have been processed
normally. Timeout values with non-numeric characters are ignored.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 13 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
devid=[device ID]
Destination printer selection by name. devid is used when the fiscal printer forwards and
manages the request destined for another fiscal printer or a non-fiscal TM printer The deviceID
name must be one that was previously configured (see Fiscal ePOS-Print XML Details
(Configuration) chapter). The specific printer that the XML is ultimately destined for is
denoted by its device ID which is passed in the query string that forms part of the URL. A null or
"local_printer" device ID indicates the use of the same printer as where the web server resides,
i.e., the same as in the host portion of the URL. local_printer can be omitted. ePOS-print
requests destined for non-fiscal TM printers must contain a device ID. If the device does not exist
an error is returned.
directio_no_status
Until normal circumstances, fpmate.cgi automatically requests the status of the printer so that it
can compile the printerStatus tag in the XML reply. On rare occasions, this causes issues. From
version 1038 onwards, whenever the directIO tag is used, this function can be deactivated. In
this case, printerStatus will be set to 00000. The following values are used:
• 0 = Automatically request the status of the printer.
• 1 = Do not request the status of the printer automatically.
If the directio_no_status parameter is not present in the URL, fpmate.cgi requests the status of
the printer.
reply_decimal_separator
Specifies the decimal separator to use in amounts in XML responses. By default, fpmate.cgi uses
the Italian comma decimal separator. If you prefer a dot, simply add the dot character as
follows:
• reply_decimal_separator=
Input XML payload values are not affected and can be either dot or comma.
Examples
12 second timeout and dot decimal separator:
• http://192.168.192.168/cgi-bin/fpmate.cgi?timeout=12000&reply_decimal_separator=.
Request to a kitchen (cucina) printer:
• http//192.168.1.1/cgi-bin/fpmate.cgi?devid=cucina
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 14 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
2.2.3 Request Message Format
A SOAP message forms part of the HTTP POST request method. A single document request is
specified in the SOAP body.
[Example]
POST /cgi-bin/fpmate.cgi?devid=local_printer&timeout=10000 HTTP/1.1
Content-Type: text/xml; charset=utf-8
Content-Length: xxxx
If-Modified-Since: Thu, 01 Jan 1970 00:00:00 GMT
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
<s:Body>
<printerCommand>
<queryPrinterStatus operator="" statusType="" />
</printerCommand>
</s:Body>
</s:Envelope>
The fiscalprint.js library automatically adds the above encapsulation.
2.2.4 Response Message Format
A SOAP message is returned as the response to the HTTP POST method. The SOAP body
contains the response document. To permit cross-domain communication, the response contains
the HTTP "Access-Control-Allow-Origin: *" header. See Fiscal Printer Intelligent Features Guide
for browser cross-domain information.
[Example]
HTTP/1.1 200 OK
Access-Control-Allow-Origin: *
Content-Type: text/xml; charset=utf-8
Content-Length: xxxx
<?xml version="1.0" encoding="utf-8"?>
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
<s:Body>
<response success="true" code="" status="xxxxx" />
</s:Body>
</s:Envelope>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 15 of 96
01/12/2023

| Epson Italia Spa  | Development Guide  | FP 000 055 EN Rev. U  |     |
| ----------------- | ------------------ | --------------------- | --- |
3  Fiscal ePOS-Print XML

The fiscal ePOS-Print XML is a printer command system that defines the main fiscal functions in XML.

This XML is intended to facilitate the control of printers, independent of hardware or operating
systems, from personal computers and POS terminals, as well as from network devices such as web
application servers, smartphones and tablet computers.

The XML structure must contain one of the following root elements as it identifies the type of request.
Root elements (also known as root nodes) have empty tags with no attributes or data. Currently none
of the XML in the entire library contains any data except for addInfo (additional information in
response  messages),  printGraphicCoupon  and  setLogo  (where  base64  binary  data  is  inserted);
everything else is passed as tags and attributes.

The last line must contain the root element closure statement. For example:

</printerFiscalReceipt>

Root Element Tag Name  Description
| printerFiscalReceipt   | Commercial document              |     |     |
| ---------------------- | -------------------------------- | --- | --- |
| printerFiscalReport    | Daily closure (X and Z reports)  |     |     |
| printerNonFiscal       | Management document              |     |     |
| printerFiscalDocument  | Invoice                          |     |     |
printerTicket  Box office ticket (known as a titolo d'accesso)
| printerCommand   | Command (for example, printer status)  |     |     |
| ---------------- | -------------------------------------- | --- | --- |
| printerCommands  | Multiple requests and programming      |     |     |
Print to non-fiscal TM printer
epos-print
(see related documentation)
fpMateConfiguration  Configure or read secondary devices table
| eposDevice  | For future use  |     |     |
| ----------- | --------------- | --- | --- |

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 16 of 96
01/12/2023

| Epson Italia Spa  |     | Development Guide  |     | FP 000 055 EN Rev. U  |     |
| ----------------- | --- | ------------------ | --- | --------------------- | --- |
3.1  XML Hierarchy

There are two types of fiscal ePOS-Print XML documents:

•  Request documents.
•  Response documents.

The documents are subdivided into two main categories:

•  Multi-command: Commercial document, Management document, Invoice, "Printer Commands"
and ePOS-Print to non-fiscal TM printer.
•  Single command: Report, "Printer Command" and FpMate configuration.

A printer receives a message from host that contains a document and after having processed the
document, sends back a message (to the same host) that contains a response document.

The tables below illustrate the main fiscal root elements and their associated sub-elements. Some of
the sub-elements can be used with more than one of these root elements such as directIO and
openDrawer. Most of the commercial document sub-elements can also be used with direct invoices
that will be explained later.

| Commercial Document         | Management Document  |     | Report               |     |     |
| --------------------------- | -------------------- | --- | -------------------- | --- | --- |
| printerFiscalReceipt        | printerNonFiscal     |     | printerFiscalReport  |     |     |
| beginFiscalReceipt          | beginNonFiscal       |     | printXReport         |     |     |
| printRecItem                | printBarCode         |     | printZReport         |     |     |
| printRecItemVoid            | printGraphicCoupon   |     | printXZReport        |     |     |
| printRecItemAdjustment      | printNormal          |     |                      |     |     |
| printRecItemAdjustmentVoid  | printRecMessage      |     |                      |     |     |
| printRecMessage             | setLogo              |     |                      |     |     |
| printRecRefund *            | endNonFiscal         |     |                      |     |     |
| printRecRefundVoid          |                      |     |                      |     |     |
| printRecRefundAdjustment    |                      |     |                      |     |     |
| printRecLotteryID           |                      |     |                      |     |     |
| printRecSubtotal            |                      |     |                      |     |     |
| printRecSubtotalAdjustment  |                      |     |                      |     |     |
| printRecSubtotalAdjustVoid  |                      |     |                      |     |     |
| printRecTotal               |                      |     |                      |     |     |
| printGraphicCoupon          |                      |     |                      |     |     |
| printBarCode                |                      |     |                      |     |     |
| endFiscalReceipt            |                      |     |                      |     |     |

* Refunds are converted to corrections (storni) on RT commercial sale documents.

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 17 of 96
01/12/2023

| Epson Italia Spa  |           | Development Guide  |                  | FP 000 055 EN Rev. U  |     |
| ----------------- | --------- | ------------------ | ---------------- | --------------------- | --- |
| Command           | Commands  |                    | Fiscal Document  | Box Office Tickets    |     |
printerCommand  printerCommands  printerFiscalDocument  printerTicket
authorizeSales  beginTraining  beginFiscalDocument  enterTicket
All the printerFiscalReceipt
commands apart from
| beginTraining  | endTraining  |     |     | beginTicket  |     |
| -------------- | ------------ | --- | --- | ------------ | --- |
printRecLotteryID and
printGraphicCoupon
endFiscalReceipt /
| endTraining  | printContentByDate  |     |     | printTicket  |     |
| ------------ | ------------------- | --- | --- | ------------ | --- |
endFiscalDocument
EFTPOSDailyClosure  printContentByNumbers    printTicketVoid
EFTPOSGetCurrentTotal  printDuplicateReceipt    printBarCode
| getDate                | printRecCash  |     |     | endTicket   |     |
| ---------------------- | ------------- | --- | --- | ----------- | --- |
| getSerialNumber        | printRecVoid  |     |     | exitTicket  |     |
| printContentByDate     | resetPrinter  |     |     |             |     |
| printContentByNumbers  | setDate       |     |     |             |     |
| printDuplicateReceipt  | setLogo       |     |     |             |     |
| printRecCash           |               |     |     |             |     |
| printRecVoid           |               |     |     |             |     |
| queryContentByDate     |               |     |     |             |     |
| queryContentByNumbers  |               |     |     |             |     |
| queryPrinterStatus     |               |     |     |             |     |
| rebootWebServer        |               |     |     |             |     |
| resetPrinter           |               |     |     |             |     |
| setDate                |               |     |     |             |     |
| setLogo                |               |     |     |             |     |

The table below illustrates the common commands that can be used in multi-command documents or
as the single command in a printerCommand document:

openDrawer
directIO
clearText
displayText

The table below illustrates the configuration, ePOS-print and Response root elements with their
associated sub-elements.

ePOS Print
| Configuration  |     |     | Response  |     |     |
| -------------- | --- | --- | --------- | --- | --- |
(TM printer)

| fpMateConfiguration  | epos-print  |     |     |     |     |
| -------------------- | ----------- | --- | --- | --- | --- |
response
| addDevice  | barcode  |     | addInfo  |     |     |
| ---------- | -------- | --- | -------- | --- | --- |

| readDevices  | cut                         |     |     |     |     |
| ------------ | --------------------------- | --- | --- | --- | --- |
| readVersion  | feed                        |     |     |     |     |
|              | text                        |     |     |     |     |
|              | Refer to ePOS document for  |     |     |     |     |

complete command set

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 18 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
3.2 Commercial Document Structure
Commercial documents must contain the following structure:
<printerFiscalReceipt>
<beginFiscalReceipt operator="" />
Sale(s)
Payment(s)
<endFiscalReceipt operator="" />
</printerFiscalReceipt>
Responses are sent after "endFiscalReceipt" has been processed. Specific commercial document
responses are described in the chapter entitled 5.4.1 Commercial Document Response File.
3.3 Management Document Structure
Management documents must contain the following structure:
<printerNonFiscal>
<beginNonFiscal operator="" />
Commands such as for text, barcodes, logos or coupons
<endNonFiscal operator="" />
</printerNonFiscal>
Responses are sent after "endNonFiscal" has been processed. Specific management document
responses are described in the chapter entitled 5.7.1 Management Document Response File.
3.4 Report Structure
This structure is used to emit reports (Z report, X report etc.). Only one of the sub-elements should
be present here since the fpmate.cgi service manages just one report command at a time.
<printerFiscalReport>
<printZReport operator="" timeout="" />
</printerFiscalReport>
Responses arrive after the reports have been emitted and if relevant whenever the RT data
transmission has been completed. Specific report responses are described in the chapter entitled
5.8.1 Report Response File.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 19 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
3.5 Command Structure
The key difference here is that the structure must only contain one command. For example:
<printerCommand>
<getDate />
</printerCommand>
Responses arrive immediately or after printing or sending. Additional information is not always
present since it depends on the command. Please see the specific command.
3.6 Commands Structure
This structure is used if you wish to send multiple command type elements, For example, multiple
Direct IO requests:
<printerCommands>
<directIO command="4015" data="09001" />
<directIO command="4015" data="10002" />
</printerCommands>
Responses are sent after the last command has been processed and indicates the printer status.
3.7 Fiscal Document Structure
The structure depends on the type of document. Please see the document types table (chapter 5.11.2
Document Types).
The following is required:
<printerFiscalDocument>
<beginFiscalDocument operator="" documentType="" … />
-----
-----
Either <endFiscalReceipt operator="" />or
<endFiscalDocument operator="" /> or
Nothing in the case of invoices based on the last commercial document.
</printerFiscalDocument>
endFiscalDocument or endFiscalReceipt is used with direct invoices. The operationType attribute is no
longer valid with invoices.
Responses are sent after either "endFiscalDocument" or "endFiscalReceipt" has been processed or
immediately in the case of invoices based on the last commercial document. Specific fiscal document
responses are described in chapter 5.11.1 Fiscal Document Response File.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 20 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
3.8 Box Office Ticket Structure
This structure is used to emit "Titoli d'Accesso" (box office tickets) in Italy. The structure must be as
follows:
<printerTicket>
<enterTicket randomNum="" controlCode="" />
<beginTicket randomNum="" controlCode="" />
<printTicket randomNum="" controlCode="" textType="R" font="1" text="TEST" />
<printTicket randomNum="" controlCode="" textType="R" font="2" text="TEST" />
-----
-----
<printTicket randomNum="" controlCode="" textType="S" font="4" text="SEAL" />
<printBarCode operator="1" position="0" width="2" height="120" hRIPosition="1"
hRIFont="A" codeType="CODE128" code="{BAFB7F9A37AD2CD64" />
<endTicket randomNum="" controlCode="" />
<exitTicket randomNum="" controlCode="" />
</printerTicket>
Tickets can also be cancelled:
<printerTicket>
<printTicketVoid randomNum="" controlCode="" />
</printerTicket>
Responses are sent after the last command has been processed. Specific box office ticket responses
are described in the chapter entitled 5.12.1 Ticket Response File.
3.9 Configuration Structure
This structure is used to configure the fpmate.cgi service so that it can manage secondary devices
(the so-called Fiscal Printer Hub Function). There is no limit to the number of devices that can be
added. It is also used to determine the fpmate.cgi service version.
<fpMateConfiguration>
<addDevice deviceId="Cucina" deviceIp="192.168.1.44" deviceType="non-fiscal"
deviceModel="TM-T70" deviceRetry="10000" />
</fpMateConfiguration>
<fpMateConfiguration>
<readVersion />
</fpMateConfiguration>
3.10 ePOS-Print Structure (for TM printer only)
The structure follows the same standard as for non-fiscal printers. Additional information is not
presented (see the ePOS-Print_eng.pdf document). This function is seldom used because most TM
printers now accept SOAP requests directly.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 21 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
3.11 Response Structure
Responses always contain the following default structure:
<response success="true" code="" status="2">
<addInfo>
<elementList>lastCommand</elementList>
<lastCommand>YY</lastCommand>
</addInfo>
</response>
Further information is reflected in additional elements whose names are also appended to the comma
delimited elementList data. This varies from command to command.
lastCommand indicates the last executed native fiscal command. Expressed as a number – See
chapter 10 Native Command Cross Reference and Communication Protocol document for reference.
Either one to four digits long with no leading zeroes. For example:
• 74 = 1-074 printer status.
• 80 = 1-080 printRecItem.
• 88 = 1-088 printer reset.
• 138 = 1-138 printer RT status.
• 278 = 1-278 EFT-POS lines.
• 6543 = Invalid command.
lastCommand can also indicate the last internally generated command.
3.12 Malformed Structures
Failure to adhere to the structure can have unforeseen results. Common errors are:
• <endFiscalReceipt /> missing – The commercial document remains open. An "INCOMPLETE
FILE" response will be returned to the browser.
• Insufficient or no payment in commercial document – endFiscalReceipt will return an error.
• </printerFiscalReceipt> missing – A parser error is immediately returned.
• Bad attribute value – The printer processes each command line up until the sub-element with
the erroneous line after which a printer error is returned.
3.13 Printer Anomalies
To counter any printer anomalies, the fpmate.cgi service automatically performs a printer reset every
time a fiscal/non-fiscal/report/document request arrives. This means for example that if a previous
commercial document was open at the time the request arrives it will be cancelled so that a new one
can be emitted.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 22 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
4 Fiscal ePOS-Print XML Details (Configuration)
4.1 FpMateConfiguration
This element is used to determine the fpmate.cgi service embedded version or to configure and read
secondary devices. The latter is only necessary when the "Hub" function is employed which allows the
"master" printer to control secondary fiscal/non-fiscal TM printers.
By virtue of networking, the fpmate.cgi service can manage as many printers as you like both fiscal
and non-fiscal. Non-fiscal TM printers are not sent requests directly – the fiscal printer acts as a
proxy. Whenever this functionality is used, the following must be configured for each secondary
device prior to use:
• Device ID.
• IP Address (the TCP port is fixed at 9100).
• Printer type (fiscal or non-fiscal).
• Printer model.
• Retry.
The information is saved internally in the fiscal printer. This is not required if the fiscal printer
operates "stand-alone". Non-fiscal TM printer requests destined for a fiscal device and vice-versa are
refused and an appropriate error is returned. To setup the fiscal printer to manage secondary
printers, an appropriate one-time configuration write request needs to be sent. This overwrites any
configuration previously performed so if the previous details need to be maintained, a configuration
read request must be performed beforehand. The configuration is not retained in the case of a printer
restart.
4.1.1 Root Elements
The root elements for configuration XML file types are:
• fpMateConfiguration.
• Response.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 23 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
4.1.2 Sub-elements
4.1.2.1 addDevice
When writing the configuration file, the addDevice sub-element is used for each distinct device and it
can be repeated as many times as you like. It has the following attributes:
N Attribute Description
Device identifier – Can be anything you like (but avoid operating system
1 deviceId
environment variable names such as HOME or PATH)
2 deviceIp IP address of the device in numerical not DNS format
3 deviceType TmPrinter or FpPrinter for example
4 deviceModel FP-90 or TM-T70 for example
5 deviceRetry Specifies the retry interval towards the secondary printer, in milliseconds
Responses contain the following structure with no additional information:
<response success="true" code="" status="xxxxxx">
</response>
4.1.2.2 readDevices
Read requests always have the following structure with no attributes:
<fpMateConfiguration>
<readDevices />
</fpMateConfiguration>
Responses are presented as additional information in the following format:
<elementList>deviceCount</elementList>
<deviceCount>xx
<deviceNumber1 deviceId="Cucina" deviceIp="192.168.1.44" deviceType="TmPrinter"
deviceModel="TM-T70" deviceRetry="10000" />
<deviceNumber2 deviceId="Servizio" deviceIp="192.168.1.45" deviceType="FpPrinter"
deviceModel="FP-90" deviceRetry="10000" />
And so on
</deviceCount>
It is also possible to view the stored file called fpMateConfiguration.xml directly from your browser:
• http://xxx.xxx.xxx.xxx/cgi-bin/fpMateConfiguration.xml
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 24 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
4.1.2.3 readVersion
This sub-element is used to determine the fpmate.cgi service embedded version. It has the following
structure with no attributes:
<fpMateConfiguration>
<readVersion />
</fpMateConfiguration>
The response is presented as additional information in the following format:
<elementList>fpmateVersion</elementList>
<fpmateVersion></fpmateVersion>
4.1.3 Adding Devices Example
The following example sets up two secondary printers:
<fpMateConfiguration>
<addDevice deviceId="Cucina" deviceIp="192.168.1.44" deviceType="TmPrinter"
deviceModel="TM-T70" deviceRetry="10000" />
<addDevice deviceId="Servizio" deviceIp="192.168.1.45" deviceType="FpPrinter"
deviceModel="FP-90" deviceRetry="10000" />
</fpMateConfiguration>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 25 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5 Fiscal ePOS-Print XML Details (Printer Documents and
Commands)
5.1 Description
In this section, root elements are described. The root element identifies the type of file. This allows
for the control of any kind of emission and the use of various commands.
First, the common attributes and sub-elements are explained. Then every root element, its sub-
elements and attributes will be described in detail.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 26 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.2 Common Attributes
Many of the attributes passed to fiscal printers are common to many sub-elements. The following
table illustrates them:
N Attribute Description
Operator ID number (range 1 to 12).
The operator attribute can be omitted. In this case, Operator 01 is
assumed.
A +50 offset can used with printRecItem, printRecRefund and
1 operator printRecItemVoid (regarding printRecItemVoid, the offset cannot be used
if voidLastItem="1"). Normally if the quantity = 1, the quantity line with
"1x" is not present. Adding the offset to the operator attribute instructs
the fiscal printer to insert the line when the quantity is exactly 1.
The offset has no effect with direct invoices.
String whose maximum length varies according to the type of emission.
Currently the maximum values are:
• Commercial documents – 38 characters.
• Direct invoices – 37 characters.
When emitting invoices based on the last commercial document, any 38-
2 description
character descriptions are truncated to 37 characters.
Descriptions that exceed limits are truncated.
Note that other attribute names with a similar meaning can have higher
maximum lengths such as the "data" attribute used with the "printNormal"
sub-element.
3 department Department ID number (range 1 to 99)
Epson fiscal printers can compute quantities from 0.001 up to 9999.999.
The fpmate.cgi service automatically rounds down quantities with more
than three decimal places. If the quantity exceeds 9999.999, an error is
4 quantity
returned. Either a comma or a full stop (period) can represent the decimal
point. Thousand separators should not be used. The value must not be
zero.
Epson fiscal printers can accept prices from 0.00 up to 9999999.99. The
unitPrice
fpmate.cgi service automatically rounds down amounts with more than
two decimal places. If it exceeds 9999999.99, an error is returned. Either
5 amount
a comma or a full stop (period) can represent the decimal point. Thousand
separators should not be used. The unitPrice and payment attributes can
payment
be zero, but the amount attribute cannot be zero.
Set the customer display description justification. The maximum number
of characters that can appear on the display on one line is 20, but
descriptions can be longer. This parameter tells the fiscal printer whether
to take the first 20 characters or the last 20 from the relative description
6 justification
text to use on the display. Set the attribute as follows:
1 = First 20 characters.
2 = Last 20 characters.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 27 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
N Attribute Description
Fiscal printers support four different font types. Set the attribute as
follows:
1 = Normal.
2 = Bold.
3 = Double height.
7 font
4 = Bold and double height.
The font attribute used with barcodes has a different meaning.
Please see the ePOS-Print_eng document for an explanation of non-fiscal
TM printer fonts.
Expressed in milliseconds with the following elements:
• directIO.
8 timeout
• printZReport.
• printXZReport.
• printRecMessage.
9 comment Ignored by the printer. Useful especially for directIO requests.
5.3 Common Sub-elements
The following table illustrates the common fiscal printer sub-elements that can be used irrespective of
the fiscal printer root element (request type). However, they cannot be used with ePOS-print non-
fiscal TM printer requests.
N Sub-element Description
1 openDrawer Open the cash drawer.
Send PDU strings
2 directIO
(allows full use of all the fiscal printer functionality).
3 clearText Blank the display.
4 displayText Send messages to the display.
5.3.1 openDrawer
Opens the cash drawer. This sub-element has only one attribute to indicate the operator.
<openDrawer operator="" />
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 28 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.3.2 directIO
Sends PDU native communication protocol strings to the fiscal printer. directIO gives the added
benefit of being able to send any one of the supported command strings to the printer so you can
make full use of all the fiscal printer functionality. Two attributes are passed – command and data. A
"timeout" attribute can also be optionally passed. The default timeout is six seconds. This overrides
an eventual query string timeout. Please refer to the "Communication Protocol" document for the
command reference. The command attribute is a concatenation of H1 and H2 and is always four
bytes long. The data attribute contains the remaining fields, and its length varies depending on the
command. The timeout is expressed in milliseconds. Care must be taken that the protocol is followed
to the letter. None of the corrective mechanisms (such as rounding and truncating) operate here. The
following example opens the cash drawer, defines operator 01 and sets an eight second timeout.
<directIO command="1050" data="01" timeout="8000" comment="Open cash drawer, operator 1
and five second timeout" />
DirectIO responses contain the following additional information:
• lastCommand – See 3.11 Response Structure.
• printerStatus – Five-byte status code. See Responses section for full explanation.
• responseCommand – Direct IO command. Should be four bytes.
• responseData – Contains the fiscal protocol PDU string returned by the fiscal printer (from the
point after the four-byte command up to but not including the checksum).
An example response message:
<response success="true" code="" status="x">
<addInfo>
<elementList>lastCommand,printerStatus,responseCommand,responseData</elementList>
<lastCommand>74</lastCommand>
<printerStatus>20010</printerStatus>
<responseCommand>1047</responseCommand>
<responseData>0121042310080001</responseData>
</addInfo>
</response>
5.3.3 clearText
Blanks the display. This sub-element has only one attribute to indicate the operator.
<clearText operator="" />
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 29 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.3.4 displayText
Sends text messages to the customer display. You cannot insert carriage returns or line feeds so use
spaces to pad out line 1 and begin line 2. This sub-element has two attributes; one to indicate the
operator and one for the text itself. The maximum number of characters is 40. This reduces to 20 if
used with printerTicket files. displayText cannot be used to program Standby display messages. In
this case directIO is used together with the 1-062 command.
<displayText operator="" data="" />
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 30 of 96
01/12/2023

| Epson Italia Spa  |                       | Development Guide  |     | FP 000 055 EN Rev. U  |     |
| ----------------- | --------------------- | ------------------ | --- | --------------------- | --- |
| 5.4               | printerFiscalReceipt  |                    |     |                       |     |

Emission of commercial documents (documenti commerciali) is performed in the same manner as for
obsolete  fiscal  receipts  (scontrini  fiscali)  in  that  the  same  printerFiscalReceipt  XML  file  type  is
maintained.

These sub-elements can be divided into commands that are used to "manage" commercial documents
and those that are used "inside" the open docment which can consist of many records of different
types. The former has only the operator attribute whereas the latter have many attributes that will be
discussed further in detail.

Management commands:

| N  Sub-element  |     | Description  |     |     |     |
| --------------- | --- | ------------ | --- | --- | --- |
1  beginFiscalReceipt  Open commercial document.
2  endFiscalReceipt  Close commercial document.
3  printRecVoid  Cancel commercial document.

Non-management commands:

| N                          | Sub-element  |                                   | Description  |     |     |
| -------------------------- | ------------ | --------------------------------- | ------------ | --- | --- |
| 1  printRecItem            |              | Item sale.                        |              |     |     |
| 2  printRecItemVoid        |              | Cancel sale (Storno in Italy).    |              |     |     |
| 3  printRecItemAdjustment  |              | Discount, surcharge or modifier.  |              |     |     |
4  printRecItemAdjustmentVoid  Cancel discount, surcharge or modifier.
| 5  printRecMessage  |     | Additional row or description.  |     |     |     |
| ------------------- | --- | ------------------------------- | --- | --- | --- |
6  printRecRefund  Refund (goods return or reso in Italy) * or modifier.
| 7  printRecRefundVoid        |     | Cancel refund or modifier.  |     |     |     |
| ---------------------------- | --- | --------------------------- | --- | --- | --- |
| 8  printRecRefundAdjustment  |     | Alias of printRecRefund.    |     |     |     |
9  printRecSubtotal  Insert a subtotal line and/or display the subtotal.
10  printRecSubtotalAdjustment  Subtotal discount or surcharge.
11  printRecSubtotalAdjustVoid  Cancel subtotal discount or surcharge.
| 12  printRecTotal       |     | Send payment.          |     |     |     |
| ----------------------- | --- | ---------------------- | --- | --- | --- |
| 13  printGraphicCoupon  |     | Print graphic coupon.  |     |     |     |
14  printBarCode  Insert a barcode (or QR or Data Matrix code).

* Refunds are automatically converted to cancellations (storni) in commercial sale documents. In
commercial refund and/or void documents, printRecRefund requires SET 14/58 and/or 14/59 to be
set accordingly to 1 / SI (not applicable to modifiers).

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 31 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
Note: Each commercial document file must comply with the following conditions:
• It must be opened.
• It must include at least one sale/refund row.
• The total amount cannot be negative.
• The payment must be completed.
• It must be closed.
Multiple PrintRecTotal lines can be used if for example a customer pays partly by cheque and partly
by cash (assuming the total due hasn't already been reached or exceeded).
Additional header lines must be placed before beginFiscalReceipt as they are preloaded in memory.
5.4.1 Commercial Document Response File
Responses contain the following additional information relative to the emitted commercial document:
• lastCommand – 74 (The printer status 1-074 command). See 3.11 Response Structure.
• printerStatus – Five-byte status code. See Responses section for full explanation.
• fiscalReceiptNumber – Daily sequence number without Z prefix.
• fiscalReceiptAmount – Document value. From fpmate.cgi service version 1.042, the document
amount is also set in the case of an automatic void (previously it was always zero).
• fiscalReceiptDate – Document date.
• fiscalReceiptTime – Document time.
• receiptISODateTime – Document date and time in the ISO format. Seconds are always zero.
From version 1.044.
• zRepNumber – Z report sequence number for the day.
• serialNumber – The eleven-character fiscal serial number of the printer. From version 1.042.
An example response message:
<response success="true" code="" status="x">
<addInfo>
<elementList>lastCommand,printerStatus,fiscalReceiptNumber,fiscalReceiptAmount,fiscalReceiptDate,
fiscalReceiptTime,receiptISODateTime,zRepNumber,serialNumber</elementList>
<lastCommand>74</lastCommand>
<printerStatus>20010</printerStatus>
<fiscalReceiptNumber>nnnn</fiscalReceiptNumber>
<fiscalReceiptAmount>yyyyy,cc</fiscalReceiptAmount>
<fiscalReceiptDate>dd/mm/yyyy</fiscalReceiptDate>
<fiscalReceiptTime>hh:mm</fiscalReceiptTime>
<receiptISODateTime>yyyymmddThhmmss</receiptISODateTime>
<zRepNumber>zzzz</zRepNumber>
<serialNumber>sssssssssss</serialNumber>
</addInfo>
</response>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 32 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.4.2 printRecItem – Sale Items
Sale items on a commercial sale document.
Refund items on a commercial refund document if flag SET 14/58 = 0 / NO.
Void items on a commercial void document if flag SET 14/59 = 0 / NO.
<printRecItem operator="" description="" quantity="" unitPrice="" department="" justification=""
/>
Optionally adding 50 to the operator number is interpreted by the printer so that the quantity line will
be included even if it's 1.
5.4.3 printRecItemVoid – Cancel Sale Items
Cancels the previous (last) sale operation or an earlier one. Cancelling an earlier (but not last) sale is
known in Italy as a storno and can be the first transaction. By setting the attribute voidLastItem="1"
the cancellation is deemed a correction rather than a storno. In this case, a printRecItem sub-element
must immediately precede this sub-element and printRecItemVoid cannot be the first transaction. The
absence of the voidLastItem attribute or if the value is "0", deems the operation a storno whereby
specific sale information must be passed just as in a sale item operation.
A storno example:
<printRecItemVoid operator="" description="" quantity="" unitPrice="" department=""
justification="" />
<printRecItemVoid voidLastItem="0" operator="" description="" quantity="" unitPrice=""
department="" justification="" />
Optionally adding 50 to the operator number is interpreted by the printer so that the quantity line will
be included even if it's 1 (voidLastItem="0" only).
A void last item example (operator number offset must not be used):
<printRecItemVoid operator="" voidLastItem="1" />
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 33 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.4.4 printRecItemAdjustment
A discount, surcharge or modifier is applied. The discount or surcharge can be either with reference
to the previous sale operation or to a specific department number. When one of the two "last sale"
options are selected, the department value is ignored and can be null or the said attribute can be
omitted. This is because the fiscal printer uses the department number relative to the last sale. When
the last sale option is selected, it cannot be the first transaction in a commercial document or direct
invoice. Modifiers require a specific department number. In all cases, the amount must be greater
than zero.
<printRecItemAdjustment operator="" adjustmentType="" description="" amount=""
department="" justification="" />
Where:
• adjustmentType determines discount/surcharge/modifier operation to perform:
o 0 = Discount on last sale.
o 3 = Discount on a department.
o 5 = Surcharge on last sale.
o 8 = Surcharge on a department.
o 10 = Deposit (Acconto).
o 11 = Omaggio (Free of Charge).
o 12 = Buono monouso (single-use voucher).
Other values are not allowed. 10, 11 and 12 relate to modifiers.
operationType alias can also be used in place of adjustmentType.
Note: A zero amount will throw a printer error 16.
5.4.5 printRecItemAdjustmentVoid
Cancels the previous (last) discount, surcharge or modifier operation. A printRecItemAdjustment sub-
element must immediately precede this sub-element.
<printRecItemAdjustmentVoid operator="" />
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 34 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.4.6 printRecMessage
Applies additional header, additional sale descriptions or trailer lines to the commercial document.
Also applies additional header and client lines to invoices (described in the printerFiscalDocument
section) plus appends or erases the EFT-POS transaction lines and sets customer ID in JSON file. Can
also be used in management documents (described in the printerNonFiscal section). One command is
required for each row except for the EFT-POS transaction lines whereby this sub-element instructs
the fiscal printer to append or erase all EFT-POS transaction lines from memory. Additional header
lines must be sent prior to beginFiscalReceipt or prior to the commercial refund or void special
opening command. The command can also be used in direct invoices with messageType 4.
<printRecMessage operator="" messageType="" index="" font="" message="" /> or
<printRecMessage operator="" messageType="4" message="" or
<printRecMessage operator="" messageType="8" clearEFTPOSBuffer="" />
where:
• messageType defines the row type as follows:
o 1 = Additional header. This type must be placed before the beginFiscalReceipt sub-element.
o 2 = Trailer (after NUMERO CONFEZIONI and before NUMERO CASSA).
o 3 = Additional trailer (promo lines after NUMERO CASSA and before barcode or QR or Data
Matrix code).
o 4 = Additional description (in the body of the commercial document or direct invoice).
o 7 = Customer Id. Sets CustomerId field in www/json_files/rec.json file (see Fiscal Printer
Intelligent Features Guide for details). The font has no relevance so the attribute can be
omitted.
o 8 = Append or erase all EFT-POS transaction lines.
• index indicates the line number:
o Range 1 to 9 for additional header (type 1).
o Range 1 to 99 for trailer and additional trailer descriptions (types 2 and 3).
o No meaning for additional row, Customer Id and EFT-POS transaction lines (types 4, 7 and 8).
In this case, the attribute can be omitted.
• font attribute can be omitted when messageType is either 4, 7 or 8.
• message represents the text to be inserted or the customer ID. The maximum lengths are as
follows:
o Message type 4 = Max 38 (or 37 with invoices).
o Message type 7 = Max 46 (although native protocol limit is 64).
o Message type 8 = Not applicable. Attribute can be omitted.
o All other message types = Max 46.
Further characters are truncated.
• clearEFTPOSBuffer attribute is only relevant when messageType is 8:
o 0 = Append EFT-POS transaction lines.
o 1 = Cancel EFT-POS transaction lines (without including them).
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 35 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.4.7 printRecRefund
Refund items on a commercial refund document if flag SET 14/58 = 1.
Void items on a commercial void document if flag SET 14/59 = 1.
Converts automatically to a correction (storno) on a commercial sale document.
Can also be used with modifiers.
When goods are returned by a customer, a commercial refund document must be emitted. This is
equivalent to "RESO MERCE" in Italy. See the 5.5 Commercial Refund Document (Documento di
Reso) section.
<printRecRefund operator="" description="" quantity="" unitPrice="" department="" justification=""
/>
Optionally adding 50 to the operator number is interpreted by the printer so that the quantity line will
be included even if it's 1.
When used with modifiers:
<printRecRefund operator="" operationType="" description="" amount="" department=""
justification="" />
Where:
• operationType determines modifier operation to perform:
o 10 = Deposit (Acconto).
o 11 = Omaggio (Free of Charge).
o 12 = Buono monouso (single-use voucher).
Other values are not allowed.
adjustmentType alias can also be used in place of operationType.
Note: A zero amount will throw a printer error 16.
5.4.8 printRecRefundAdjustment
Alias of printRecRefund.
5.4.9 printRecRefundVoid
Cancels the previous (last) refund or modifier operation. A printRecRefund sub-element must
immediately precede this sub-element.
<printRecRefundVoid operator="" />
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 36 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.4.10 printRecLotteryID
This command pre-loads the national lottery unique customer code and should be placed before
printRecTotal. Also known as deferred lottery code. This command is also used whenever the special
AAAAAAAA code is used with certain Commercial Refund and Void documents.
<printRecLotteryID operator="" code="" />
where:
• code specifies the unique code.
5.4.11 printRecSubtotal
This command allows a real-time subtotal line to be inserted and/or shown on the display.
<printRecSubtotal operator="" option="" />
where:
• option sets the subtotal option:
o 0 = Insert line and show on the display.
o 1 = Only insert line.
o 2 = Only show on the display.
If option 3 (request subtotal amount) is passed, the fpmate.cgi service ignores this sub-element
and continues to the next one.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 37 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.4.12 printRecSubtotalAdjustment
A discount or surcharge is applied on the subtotal. The department attribute is ignored and can be
null or the attribute itself can be omitted. Discounts and surcharges are applied automatically and
proportionally to each department based on the individual department total for this specific
commercial document or direct invoice. Amount must be greater than zero. Any departments
programmed with the "Sales attribute" set to 01 are ignored (from BN 252). If a modifier transaction
precedes this command, firmware BN 252 or greater is required otherwise Error 17 is returned.
<printRecSubtotalAdjustment operator="" adjustmentType="" description="" amount=""
justification="" />
where:
• adjustmentType determines discount/surcharge operation to perform:
o 1 = Discount on subtotal with subtotal line.
o 2 = Discount on subtotal without subtotal line.
o 6 = Surcharge on subtotal with subtotal line.
o 7 = Surcharge on subtotal without subtotal line.
Other values are not allowed.
Note: A zero amount will throw a printer error 16.
5.4.13 printRecSubtotalAdjustVoid
Cancels the previous (last) discount/surcharge on subtotal operation. Fixed wordings are used so only
the operator attribute needs to be passed. A printRecSubtotalAdjustment sub-element must
immediately precede this sub-element.
<printRecSubtotalAdjustVoid operator="" />
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 38 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.4.14 printRecTotal
One or more commands can be sent; more than one means that the payment is composed of several
partial payments. In this case, once the total has been reached or exceeded, no more payment
commands can be sent.
Note that insufficient payments are reflected in the wording "DIFFERENZA" on the display whereas
payments with change show "RESTO". If the payment amount exactly equals the total outstanding to
pay, the description attribute value will be shown on the display with the appropriate justification.
The description on the document however will always be the description attribute value.
<printRecTotal operator="" description="" payment="" paymentType="" index="" justification=""
/>
where:
• paymentType indicates the payment method:
o 0 = Cash.
o 1 = Cheque.
o 2 = Credit or electronic (e.g., transfer (Bonifico), via Smartphone, credit cards etc).
Credit is now interpreted automatically by the printer as mixed not paid (5 index 0).
o 3 = Ticket.
o 4 = Multiple tickets.
o 5 = Not paid.
o 6 = Payment discount.
• index can be used with cash, electronic or tickets to select a specific totaliser. In the case of
multiple tickets, index is used to indicate the quantity. With respect to Not paid and Payment
discount, index specifies the sub-type. index has no relevance with cheques. If omitted, the
default value 1 is assumed. The following ranges are available:
o Cash = 0 to 5.
o Credit = 0 (same as paymentType 5 index 0).
o Electronic = 1 to 10.
o Ticket = 1 to 10.
o Multiple tickets = 1 to 99.
o Not paid is as follows:
• 0 = Mixed (goods and services).
• 1 = Goods.
• 2 = Services.
• 3 = Invoice to follow.
• 4 = RT invoice (for future use).
• 5 = SSN (National Health Service).
o Payment discount is as follows:
• 0 = Generic.
• 1 = Multi-use voucher.
The Communication Protocol document describes in detail the 1-084 command.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 39 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.4.15 printGraphicCoupon
One graphic coupon can be printed at the end of the commercial document after the additional row,
description or barcode. The sub-element must be placed between beginFiscalReceipt and
endFiscalReceipt even though the coupon is printed after all the trailer lines, barcode / QR or Data
Matrix code and FOOTER. The binary data must be supplied in the base64 format and is passed as
element data after the attributes rather than being a specific attribute value. The sub-element cannot
be auto closed with /> and must therefore contain the closing sub-element name prepended with /.
Do not use this command to print coupons without base64 data – It is not meant to be used with files
uploaded via the upload.cgi service. The maximum Base 64 data size is 26668 bytes which
corresponds with an unencoded limit of 20000 bytes.
<printGraphicCoupon operator="" graphicFormat="" >base64 data</printGraphicCoupon>
where:
• graphicFormat indicates the original image format (irrespective of the base 64 encoding):
o B = BMP.
o R = Raster (file created with the Epson BMP to Raster utility or ESC/POS sequence).
The data attribute is obsolete and should be omitted.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 40 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.4.16 printBarCode
Barcodes or QR or Data Matrix codes are added at the end of the commercial document after the
additional trailer lines but before the FOOTER. Only one code can be managed in a commercial
document unless the paper cut native command is used (1-137). Different attributes can be used
depending on the code type:
For standard barcodes:
<printBarCode operator="" position="" width="" height="" hRIPosition="" hRIFont="" codeType=""
code="" />
For QR codes:
<printBarCode operator="" qRCodeAlignment="" qRCodeSize ="" qRCodeErrorCorrection=""
codeType="" code="" />
For Data Matrix codes:
<printBarCode operator="" qRCodeAlignment="" qRCodeSize ="" codeType="95" code="" />
where:
• position defines the starting position from the left margin (range 0 to 511). Three special values
can also be used:
o 900 = Left aligned.
o 901 = Centred.
o 902 = Right aligned.
This attribute is not used with QR or Data Matrix codes and can therefore be omitted.
• qRCodeAlignment defines the QR or Data Matrix code position as follows:
o 0 = Left aligned.
o 1 = Centred.
o 2 = Right aligned.
• width indicates the print dot width of each distinct bar (range 1 to 6). This attribute is not used
with QR or Data Matrix codes and can therefore be omitted. Please note that not all readers are
able to read barcodes with a 1 dot width.
• height indicates the height of the bar code measured in print dots (range 1 to 255). This
attribute is not used with QR or Data Matrix codes and can therefore be omitted.
• qRCodeSize indicates the QR or Data Matrix code dimension (range 1 to 16).
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 41 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
• hRIPosition selects one of three ways to manage the alphanumeric representation of the
barcode or to disable it altogether. This attribute is not used with QR or Data Matrix codes and
can therefore be omitted. The options are as follows:
o 0 = Disabled
o 1 = Above the barcode
o 2 = Below the barcode
o 3 = Below and above the barcode
• qRCodeDataType indicates whether the QR or Data Matrix code data is alphanumeric or binary.
When binary is chosen, the code attribute value is represented by pairs of hexadecimal digits. For
example, HELLO = 48454C4C4F. The options are as follows:
o alphaNumeric or 0
o binary or 9
• hRIFont indicates the font to be used for the HRI string. This attribute is not used with QR or
Data Matrix codes and can therefore be omitted. The options are as follows:
o A
o B
o C
• qRCodeErrorCorrection specifies the level of error correction to employ (range 0 to 3). This
attribute is not used with Data Matrix codes:
o 0 = Low (smallest dimension)
o 1 = Medium low
o 2 = Medium high
o 3 = High (largest dimension)
• codeType indicates the barcode or QR or Data Matrix code standard. Choose from one of the
following:
o UPC-A / 65
o UPC-E / 66
o EAN13 / 67
o EAN8 / 68
o CODE39 / 69
o ITF / 70
o CODABAR / 71
o CODE93 / 72
o CODE128 / 73
o 74 to 78 *
o QRCODE1 / 91
o QRCODE2 / 92
o 95 *
* 74 to 78 and 95 do not have an alphanumeric alias. See Communication Protocol document for
code types (command H1=1 H2=075).
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 42 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
• code represents the barcode or QR or Data Matrix code itself. QR or Data Matrix codes up to 256
characters are supported. If the qRCodeDataType attribute indicates a binary representation, this
attribute value is represented by pairs of hexadecimal digits. For example, HELLO = 48454C4C4F
Important Notes:
• The character set and the string length are defined by the standards related to each bar code
system.
• The starting position, the string length and the barcode width must be defined according to the
paper roll width. If there is not enough room width wise, the barcode will not be printed at all.
• According to the CODE128 standard, one of the following character sets must be specified:
• CODE A. To select CODE A, the first two characters of the "code" attribute must be "{A".
• CODE B. To select CODE B, the first two characters of the "code" attribute must be "{B".
• CODE C. To select CODE C, the first two characters of the "code" attribute must be "{C".
When employing CODE128, note that these first two characters are not part of the bar code
itself and are therefore not part of the barcode data. They are only present to select the
character set.
• The three attributes qRCodeAlignment, qRCodeSize and qRCodeDataType should only be used if
codeType is QRCODE1, QRCODE2 or 95.
• The qRCodeErrorCorrection attribute should only be used if codeType is QRCODE1 or QRCODE2.
• The five attributes position, width, height, hRIPosition and hRIFont should not be used if
codeType is QRCODE1 or QRCODE2 or 95.
• CODABAR strings must contain the start and stop characters.
• QRCODE2 is the preferred QR Code variant. QRCODE1 format is often incompatible with
Smartphone apps.
Please refer to chapter entitled H1=1; H2=075 – PRINT BARCODE, QR CODE OR DATA MATRIX
CODE in the Communication Protocol document for complete details.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 43 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.5 Commercial Refund Document (Documento di Reso)
Epson RT fiscal printers can emit commercial refund documents related to goods refund operations.
The commands allowed depend on the SET 14/58 flag. In Ndc mode (1 / SI), the same commands as
for obsolete credit notes are allowed and the same rules are followed. In non-Ndc mode (0 / NO), the
same commands as for commercial documents are allowed and the same rules are followed. The root
element remains printerFiscalReceipt. If the original document exists on the EJ, individual totals for
each of the 19 tax groups present in the refund document cannot exceed the same totals in the
original document. To check whether a specific document can be used as the reference document, a
query document status request can be performed (9-205 command). If the original commercial
document was emitted on a different RT printer, please also refer to the "10.3 Deferred Lottery Code
and Special AAAAAAAA Code" chapter in the Communication Protocol document.
5.5.1 Commercial Refund Document Response File
Commercial refund document responses are identical to commercial document responses.
5.5.2 Opening a Commercial Refund Document
To open a commercial refund document, a special type 4 "printRecMessage" sub-element must be
used that has to conform to one of four possible formats:
• REFUND zzzz nnnn ddmmyyyy sssssssssss
• REFUND zzzz nnnn ddmmyyyy POS
• REFUND zzzz nnnn ddmmyyyy VR
• REFUND zzzz nnnn ddmmyyyy ND
where:
• zzzz equals the four-digit Z report number.
• nnnn equals the four-digit document number.
• ddmmyyyy equals the date.
• sssssssssss equals the eleven-character fiscal serial number of the printer. Can also be one
of the three POS, VR and ND keywords.
See Communication Protocol document for full explanation of POS, VR and ND formats. In this case,
zzzz and nnnn can be both 0000 if the reference details are unknown. It is important to use capitals
and separate the fields with blanks. beginFiscalReceipt is not required with commercial refund
documents but can be still used for conformity if desired (placing it after printRecMessage). If the
fiscal serial number is not the same as the printer that receives the request, an EJ search is not
performed. Currently there is no fiscal printer intercommunication function. The special
printRecMessage command must be the first in the commercial refund document sequence (but after
any type 1 "printRecMessage" optional additional header lines). The RESO MERCE wording has been
deprecated. Please see the Communication Protocol document for full details.
5.5.3 Closing a Commercial Refund Document
The same rules as for commercial documents are followed.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 44 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.6 Commercial Void Document (Documento di Annullo)
Epson RT fiscal printers can emit commercial void documents. It means for example that an
erroneously emitted commercial document can be completely voided. With automatic voiding, only
printRecMessage is used otherwise the commands allowed depend on the SET 14/59 flag. In Ndc
mode (1 / SI), the same commands as for obsolete credit notes are allowed and the same rules are
followed. In non-Ndc mode (0 / NO), the same commands as for commercial documents are allowed
and the same rules are followed. printRecMessage can be followed by the original transactions in case
the document is not found. If the original document exists on the EJ, the opening command will
automatically emit and close the new void document. In this case, any further commands are
ignored. Before proceeding, a query document status request can be optionally performed to
ascertain whether a specific document can be used as the reference document (9-205 command). If
the original commercial document was emitted on a different RT printer, please also refer to the
"10.3 Deferred Lottery Code and Special AAAAAAAA Code" chapter in the Communication Protocol
document.
5.6.1 Commercial Void Document Response File
Automatic printRecMessage responses and non-automatic responses are identical to commercial
document responses.
5.6.2 Opening or Automatically Voiding a Commercial Void Document
To open or automatically void a commercial void document, a special type 4 "printRecMessage" sub-
element must be used that has to conform to one of four possible formats:
• VOID zzzz nnnn ddmmyyyy sssssssssss
• VOID zzzz nnnn ddmmyyyy POS
• VOID zzzz nnnn ddmmyyyy VR
• VOID zzzz nnnn ddmmyyyy ND
where:
• zzzz equals the four-digit Z report number.
• nnnn equals the four-digit document number.
• ddmmyyyy equals the date.
• sssssssssss equals the eleven-character fiscal serial number of the printer.
See Communication Protocol document for full explanation of POS, VR and ND formats. In this case,
zzzz and nnnn can be both 0000 if the reference details are unknown. It is important to use capitals
and separate the fields with blanks. beginFiscalReceipt is not required with commercial void
documents but can be still used for conformity if desired (placing it after printRecMessage). If the
fiscal serial number is not the same as the printer that receives the request, an EJ search is not
performed. Currently there is no fiscal printer intercommunication function. The special
printRecMessage command must be the first in the commercial void document sequence (but after
any type 1 "printRecMessage" optional additional header lines). The ANNULLAMENTO wording has
been deprecated. If the document is found and a commercial void document is automatically emitted,
XML lines after printRecMessage are not processed. If the document was found but flag SET 14/68
ANNULLO SEMI MAN. = 1 / SI, the void document remains open. In this case, the replicated
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 45 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
document must be fiscally identical (partial void is not permitted). Please see the Communication
Protocol document for full details.
5.6.3 Closing a Commercial Void Document (non-automatic only)
The same rules as for commercial documents are followed.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 46 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.7 printerNonFiscal
Emission of management documents (documenti gestionali) is performed in the same manner as for
obsolete non-fiscal receipts (scontrini non-fiscali) in that the same printerNonFiscal XML file type is
maintained.
The relative sub-elements can be divided into commands that are used to "manage" them and those
that are used "inside" the individual document (which consists of only a few commands when
compared to a commercial document). Management sub-elements only have the operator attribute
whereas the others have many attributes that will be discussed further in detail. printerNonFiscal
cannot be used with non-fiscal TM printers.
Management commands:
N Sub-element Description
1 beginNonFiscal Open management document.
2 endNonFiscal Close management document.
Non-management commands:
N Sub-element Description
1 printBarCode Barcode, QR code or Data Matrix code.
2 printGraphicCoupon Graphic coupon.
3 printNormal Free text row.
4 printRecMessage Insert or erase EFT-POS response lines.
Upload logos to NVRAM and program
5 setLogo
SET15 HEADER and FOOTER indexes.
5.7.1 Management Document Response File
Responses only contain the two basic additional information entries – lastCommand (see 3.11
Response Structure) and printerStatus. An example response message:
<response success="true" code="" status="x">
<addInfo>
<elementList>lastCommand,printerStatus</elementList>
<lastCommand>74</lastCommand>
<printerStatus>00100</printerStatus>
</addInfo>
</response>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 47 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.7.2 printBarCode
Barcodes, QR codes or Data Matrix codes in management documents use the same commands and
rules as described in the printerFiscalReceipt section 5.7.2 printBarCode. However, unlike a
commercial document (in standard mode without paper cut deactivation), there is no limit to the
number of barcodes, QR codes or Data Matrix codes that can be included. Codes that are received
are added immediately.
5.7.3 printGraphicCoupon
The printing of graphic coupons in management documents uses the same commands and rules as
described in the printerFiscalReceipt section 5.4.15 printGraphicCoupon. The only difference is that
while in commercial document mode the graphic coupon can only be printed once at the end of the
print-out, in management document mode it can be printed anywhere in the document body and
more than once. The printing of several different graphic images is therefore allowed. The sub-
element must be used between beginNonFiscal and endNonFiscal.
The data attribute is obsolete and should be omitted.
5.7.4 printNormal
Inserts a free text row. All four fonts are supported. The format is as follows:
<printNormal operator="" font="" data="" />
where:
• data contains the text to be inserted (max 46 characters).
5.7.5 printRecMessage
When used in a management document, the messageType attribute must be set to 8 (insert or
erase all EFT-POS transaction lines). The only attribute necessary apart from the operator is
clearEFTPOSBuffer. All other attributes can be omitted. See 5.4.6 printRecMessage.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 48 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.7.6 setLogo
setLogo in a management document can perform one of three functions:
1. Logo upload to NVRAM or
2. Index programming (SET 15 / 09, 10, 19 and 20) or
3. Both the above
When uploading logos to NVRAM, the binary data must be supplied in the base64 format. It is passed
as element data after the attributes rather than being a specific attribute value. In this case, the sub-
element cannot be auto closed with /> and must therefore contain the closing sub-element name
prepended with /. Graphic logo uploading to NVRAM must be done via a management document.
setLogo can also be used in a printerCommand or printerCommands file but in this case only the
indexes can be programmed. Do not use this command to upload logos to NVRAM without base64
data – It is not meant to be used with files uploaded via the upload.cgi service. The maximum Base
64 data size is 26668 bytes which corresponds with an unencoded limit of 20000 bytes.
<setLogo operator="" location="" index="" option="0" graphicFormat="" >base64 data</setLogo>
<setLogo operator="" index="1" option="1" graphicFormat="B" >base64 data</setLogo>
<setLogo operator="" option="1" graphicFormat="R" >base64 data</setLogo>
<setLogo location="" index="" option="2" />
where:
• location defines where the logo will be printed. To program two different logos as HEADER and
FOOTER would require two distinct setLogo sub-elements. They could of course reside in a single
XML file. The options are as follows:
o 0 = All positions (HEADER and FOOTER for commercial documents, management documents
plus HEADER and FOOTER for invoices).
o 1 = Commercial document and management document HEADER only.
o 2 = Commercial document and management document FOOTER only.
o 3 = Invoice HEADER only.
o 4 = Invoice FOOTER only.
• index specifies the number that will be programmed in the positions specified by the location
attribute. Values range from 0 to 9. Zero deactivates logo printing. index is also required if the file
format is BMP, but in this case must not be zero. Raster files created by the BMP to Raster utility
on the other hand already contain the index in the .bin file header (based on the key code pair
values specified during the conversion).
• option specifies one of three modes as follows:
o 0 = Upload and SET 15 programming.
o 1 = Upload only.
In this case, the location attribute is not necessary, the index attribute is only necessary if the
graphic format is BMP.
o 2 = SET 15 programming only.
In this case since base64 data is not supplied, the setLogo sub-element can be auto closed
with /> and the graphicFormat attribute can be omitted. The operator attribute is also not
required.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 49 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
• graphicFormat specifies one of two formats (before base 64 encoding) as follows:
o B = BMP.
o R = Raster (File created with Epson BMP to Raster utility).
The data attribute is obsolete and should be omitted.
Alignment
NVRAM logo horizontal alignment can be set on the printer. The setting is global for all NVRAM logos
irrespective of the upload method. Does not apply to coupons (printGraphicCoupon). The SET 15/22
HEADER/FOOTER POSIZ. Setting has three possible values:
o 000 = Left.
o 001 = Centred.
o 002 = Right.
Example setting centred:
<printerCommand>
<directIO command="4015" data="22001" comment="NVRAM logos centred alignment" />
</printerCommand>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 50 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.8 printerFiscalReport
The fpmate.cgi service can instruct the printer to perform a daily fiscal closure (Z report), a daily
financial report (X report) or both. Only the operator attribute is necessary. A timeout attribute can be
used (except printXReport). This is necessary to allow time for data transmission to the tax authority
server. Only one report command is used per request file. Common commands such as displayText
can however be used but must be placed before the report command. See examples at the end of
this document.
Sub-element Description
Daily financial report (X Report).
printXReport
Default timeout ten seconds.
Daily fiscal closure (Z Report). *
printZReport
Default timeout ten seconds.
X Report followed immediately by Z report. *
printXZReport
Default timeout 12 seconds.
* Data transmission to the tax authority server occurs automatically.
5.8.1 Report Response File
Report responses contain the following additional information:
• lastCommand – See 3.11 Response Structure.
• printerStatus – Five-byte status code. See Responses section for full explanation.
• zRepNumber – Equals the Z report sequence number (the emitted closure). [1]
• dailyAmount – Equals the cumulative daily amount.
• serialNumber – The eleven-character fiscal serial number of the printer. From version 1.042.
An example response message:
<response success="true" code="" status="x">
<addInfo>
<elementList>lastCommand,printerStatus,zRepNumber,dailyAmount,serialNumber
</elementList>
<lastCommand>74</lastCommand>
<printerStatus>20110</printerStatus>
<zRepNumber>11</zRepNumber> [1]
<dailyAmount>332,33</dailyAmount>
<serialNumber>99IEB004001</serialNumber>
</addInfo>
</response>
[1] In the case of the RT Server, zRepNumber is not incremented immediately, so bear in mind that
the real value for the day (just closed) is zRepNumber + 1.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 51 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.8.2 Report Request Types
The following three report types are supported:
N Sub-element Description XML
1 printXReport Financial report only. <printXReport operator="" />
2 printZReport Fiscal daily closure only. <printZReport operator="" timeout="" />
Financial report and fiscal
3 printXZReport daily closure (in that <printXZReport operator="" timeout="" />
order).
The "timeout" value is expressed in milliseconds.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 52 of 96
01/12/2023

| Epson Italia Spa  |                 | Development Guide  |     |     |     | FP 000 055 EN Rev. U  |     |     |
| ----------------- | --------------- | ------------------ | --- | --- | --- | --------------------- | --- | --- |
| 5.9               | printerCommand  |                    |     |     |     |                       |     |     |

The fpmate.cgi service has the capability to extract administrative/diagnostic information from a fiscal
printer as well as perform resets. Only one command can be used per request file. If you wish to
send more than one, please use the alternative printerCommands keyword. Common commands such
as displayText but not directIO can however be used but must be placed before the main command.
See examples at the end of this document. The following table lists the commands:

| N                  | Sub-element  |                                        |             | Description  |            |            |                 |       |
| ------------------ | ------------ | -------------------------------------- | ----------- | ------------ | ---------- | ---------- | --------------- | ----- |
| 1  authorizeSales  |              | Activates EFT-POS electronic payment.  |             |              |            |            |                 |       |
|                    |              | Activates                              | training    | mode  (MF    | mode       | only).     | If  commercial  |       |
|                    |              | documents                              | have  been  | issued       | following  | a  fiscal  | closure,        | this  |
2  beginTraining
command is inhibited (a closure must be requested beforehand
either by executing a printXZReport or a printZReport command).
3  EFTPOSDailyClosure  Instructs POS terminal to perform its own daily closure.
4  EFTPOSGetCurrentTotal  Reads current daily totals from POS terminal.
| 5  endTraining  |     | Deactivates training mode (MF mode only).  |     |     |     |     |     |     |
| --------------- | --- | ------------------------------------------ | --- | --- | --- | --- | --- | --- |
6  getDate  Retrieves the printer's date and time based on its own clock.
7  getSerialNumber  Retrieves the printer's 11-character RT serial number.
8  printContentByDate
Manages Electronic Journal data.
9  printContentByNumbers
|     |     | Emits  a  | management  | document  | with  | the  content  | of  the  | last  |
| --- | --- | --------- | ----------- | --------- | ----- | ------------- | -------- | ----- |
10  printDuplicateReceipt
emitted commercial document. Must be logged in.
| 11  printRecCash  |     | Performs CASH IN or CASH OUT operations.  |     |     |     |     |     |     |
| ----------------- | --- | ----------------------------------------- | --- | --- | --- | --- | --- | --- |
12  printRecVoid  Cancels any open commercial document or direct invoice.
13  queryContentByDate
Reads Electronic Journal data. Must be logged in.
14  queryContentByNumbers
15  queryPrinterStatus  Retrieves printer basic or RT status.
Resets fiscal printer. Cancels any open commercial documents or
16  resetPrinter
invoices. Closes any open management documents.
| 17  setDate  |     | Sets the date and time.  |     |     |     |     |     |     |
| ------------ | --- | ------------------------ | --- | --- | --- | --- | --- | --- |
Programs SET 15 HEADER and FOOTER indexes for commercial
18  setLogo
documents, management documents and invoices.

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 53 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.9.1 Command Response File
Command responses incorporate the basic additional information entry – lastCommand (see 3.11
Response Structure) with command specific elements which are described in each separate
command.
A typical response example:
<response success="true" code="" status="x">
<addInfo>
<elementList>lastCommand,cpuRel,mfRel,mfStatus,fpStatus</elementList>
<lastCommand>74</lastCommand>
<cpuRel>07.00</cpuRel>
<mfRel>04.3</mfRel>
<mfStatus>0</mfStatus>
<fpStatus>00110</fpStatus>
</addInfo>
</response>
5.9.2 authorizeSales
Activates EFT-POS payment authorisation. The only attributes necessary are operator and amount.
<authorizeSales operator="" amount="" />
The following additional information is provided in the response:
<elementList>lastCommand,printerStatus,paymentResult,lineCount</elementList>
<lastCommand>278</lastCommand>
<printerStatus>00110</printerStatus>
<paymentResult><Max 122-byte string from POS></paymentResult>
<lineCount>31
<lineNumber1> INGENICO ITALIA SPA </lineNumber1>
<lineNumber2> DIVISIONE MONETICA </lineNumber2>
…
…
<lineNumber31>Nessun addebito eseguito </lineNumber31>
</lineCount>
5.9.3 beginTraining (MF mode only)
Does not currently enter "Demo RT" mode.
No attributes are required. Entering training mode is only possible if no commercial documents have
been issued following a daily fiscal closure.
<beginTraining />
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 54 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.9.4 EFTPOSDailyClosure
Instructs POS terminal to perform its own daily closure.
<EFTPOSDailyClosure operator="" terminalID="" registerID="" />
where:
• terminalID should correspond with the SET 31 POS terminal ID setting. Must be eight digits.
• registerID usually set to 00000000 (Fiscal printer ID field normally ignored by POS terminals).
Must be eight digits.
Depending on the outcome, the following additional information is provided in the response:
Positive Outcome (transactionResult = 00)
<elementList>lastCommand,terminalID,messageCode,transactionResult,terminalDailyTotal,hostDa
ilyTotal,EFTPOSReplyString</elementList>
<lastCommand>139</lastCommand>
<terminalID></terminalID>
<messageCode>C</messageCode>
<transactionResult>00<transactionResult>
<terminalDailyTotal></terminalDailyTotal>
<hostDailyTotal></hostDailyTotal>
<EFTPOSReplyString><Entire POS terminal reply string></EFTPOSReplyString>
Both totals are expressed as a 16-digit amount in cents without a decimal separator and with leading
zeroes.
Example EFTPOSReplyString:
• 123456780C0000000000000000260000000000000026
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 55 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
Negative Outcome (transactionResult = 01)
<elementList>lastCommand,terminalID,messageCode,transactionResult,failureDescription,actionC
ode,EFTPOSReplyString</elementList>
<lastCommand>139</lastCommand>
<terminalID></terminalID>
<messageCode>C</messageCode>
<transactionResult>01<transactionResult>
<failureDescription></failureDescription>
<actionCode></actionCode>
<EFTPOSReplyString><Entire POS terminal reply string></EFTPOSReplyString>
failureDescription contains the eventual error description generated by the POS terminal of up to 19
characters.
actionCode contains the eventual code generated by the POS terminal of up to three bytes.
Example EFTPOSReplyString:
• 123456780C01ERRORE CHIUSURA 1239990000000000
5.9.5 EFTPOSGetCurrentTotal
Request current daily totals from POS terminal.
<EFTPOSGetCurrentTotal operator="" terminalID="" registerID="" />
where:
• terminalID should correspond with the SET 31 POS terminal ID setting. Must be eight digits.
• registerID usually set to 00000000 (Fiscal printer ID field normally ignored by POS terminals).
Must be eight digits.
The following additional information is provided in the response:
<elementList>lastCommand,terminalID,messageCode,transactionResult,currentTotal,EFTPOSRepl
yString</elementList>
<lastCommand>139</lastCommand>
<terminalID></terminalID>
<messageCode>T</messageCode>
<transactionResult><00 = positive or 01 = negative><transactionResult>
<currentTotal></currentTotal>
<EFTPOSReplyString><Entire POS terminal reply string></EFTPOSReplyString>
Total is expressed as a 16-digit amount in cents without a decimal separator and with leading zeroes.
Example EFTPOSReplyString:
• 123456780T000000000000000026000000
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 56 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.9.6 endTraining (MF mode only)
Does not currently exit "Demo RT" mode.
No attributes are required.
<endTraining />
5.9.7 getDate
No attributes are required. Retrieves the fiscal printer current date and time.
<getDate />
The following additional information is provided in the response:
<elementList>day,month,year,hour,minute</elementList>
<day></day>
<month></month>
<year></year>
<hour></hour>
<minute></minute>
5.9.8 getSerialNumber
Used to ascertain the full 11-character RT serial number. From version 1.043.
<getSerialNumber operator="" />
The following additional information is provided in the response:
<elementList>serialNumber</elementList>
<serialNumber></serialNumber>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 57 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.9.9 printContentByDate
The printer must be in the logged in condition otherwise Error 17 impossible now is returned.
Used to reprint commercial documents, invoices and ticket box office slips that have been stored in
the MPD (EJ).
<printContentByDate operator="" dataType="" fromDay="" fromMonth="" fromYear="" toDay=""
toMonth="" toYear="" />
where:
• dataType indicates the type of data to collect:
o 0 = All.
o 1 = Commercial documents (including refunds and voids).
o 2 = Invoices.
o 3 = Box office tickets (Titoli di Accesso).
o 4 = Obsolete.
o 5 = Obsolete.
o 6 = Commercial documents with at least one electronic payment.
(from "native" firmware 9.01 and "modified" firmware 11.04).
• fromDay indicates the start day expressed in one or two digits.
• fromMonth indicates the start month expressed in one or two digits.
• fromYear indicates the start year expressed in either two or four digits.
• toDay, toMonth and toYear together indicate the end date in the same format as the three
"from" attributes.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 58 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.9.10 printContentByNumbers
The printer must be in the logged in condition otherwise Error 17 impossible now is returned.
<printContentByNumbers operator="" dataType="" day="" month="" year="" fromNumber=""
toNumber="" />
where:
• dataType has the same options as printContentByDate.
• day indicates the day expressed in one or two digits.
• month indicates the month expressed in one or two digits.
• year indicates the year expressed in either two or four digits.
• fromNumber indicates the first number of the commercial document to print for example.
Values range from 1 to 9999.
• toNumber indicates the last number of the commercial document to print for example. Values
range from 1 to 9999.
5.9.11 printDuplicateReceipt
The printer must be in the logged in condition otherwise Error 17 impossible now is returned.
The last commercial document (including refund or void variants) is reprinted. This command cannot
print commercial documents issued prior to a fiscal daily closure. Since originals cannot by law be
reprinted in the same format, copies are in fact management documents that contain the original
lines as content read from the MPD (EJ).
<printDuplicateReceipt operator="" />
5.9.12 printRecCash
This command is used when cash or cheques are paid in or out of the cash drawer.
<printRecCash operator="" direction="" form="" amount="" />
where:
• direction is either "in" or "out".
• form is either "cash" or "cheque" / "check".
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 59 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.9.13 printRecVoid
The current commercial document or direct invoice is cancelled.
<printRecVoid operator="" />
If JavaPOS mode is active, the closure command is still required but endFiscalReceipt and
endFiscalDocument are not supported in printerCommand and printerCommands file types. In this
case a directIO call must be made:
<printerCommands />
<printRecVoid operator="" />
<directIO command="1087" data="" comment="endFiscalReceipt. Data = operator number
expressed as two digits" />
</printerCommands />
Since printRecVoid can be complicated, Epson recommends resetPrinter which resets the printer
irrespective of the JavaPOS mode.
5.9.14 queryContentByDate
The printer must be in the logged in condition otherwise Error 17 impossible now is returned.
Used to collect and return EJ or MPD data in an array.
<queryContentByDate operator="" dataType="" fromDay="" fromMonth="" fromYear="" toDay=""
toMonth="" toYear="" />
Where the attributes follow the same rules as for printContentByDate.
The content is contained in the additional information portion in the following format:
<elementList>lastCommand,printerStatus,lineCount</elementList>
<lastCommand>74</lastCommand>
<printerStatus>00110</printerStatus>
<lineCount>
<lineNumber1>xxxxxxxxxxxxxx</lineNumber1>
<lineNumber2>xxxxxxxxxxxxxx</lineNumber2>
And so on
</lineCount>
No fixed line limit has been set. The fpmate.cgi service continually monitors the free memory
available whilst the query is in progress. If no more free memory is available, the query is terminated.
In this case, the last line wording is set to "OUT OF MEMORY" so that the user is notified.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 60 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.9.15 queryContentByNumbers
The printer must be in the logged in condition otherwise Error 17 impossible now is returned.
Used to collect and return the Electronic Journal data in an array.
<queryContentByNumbers operator="" dataType="" day="" month="" year="" fromNumber=""
toNumber="" />
Where the attributes follow the same rules as for printContentByNumbers.
The content is contained in the additional information portion and is in the same format as
queryContentByDate. The same limits apply.
5.9.16 queryPrinterStatus
Retrieves one of two types of fiscal printer status. The operator attribute is necessary plus a
statusType indication attribute.
<queryPrinterStatus operator="" statusType="" />
where:
• statusType is either "0" for basic status or "1" for RT status.
The following additional information is provided in the basic status response:
<elementList>lastCommand,cpuRel,mfRel,mfStatus,fpStatus</elementList>
<lastCommand>74</lastCommand>
<cpuRel></cpuRel>
<mfRel></mfRel>
<mfStatus></mfStatus>
<fpStatus></fpStatus>
where:
• cpuRel indicates the fiscal board firmware version.
• mfRel indicates the MPR (fiscal memory) firmware version.
• mfStatus indicates the MPR (fiscal memory) status (OK, FULL etc.).
• fpStatus indicates the printer status (same as printerStatus five-byte code). See Responses
section for full explanation.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 61 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
The following additional information is provided in the RT status response:
<elementList>
lastCommand,rtType,rtMainStatus,rtSubStatus,rtDailyOpen,rtNoWorkingPeriod,rtFileToSend,
rtOldFileToSend,rtFileRejected,rtExpiryCD,rtExpiryCA,rtTrainingMode,rtUpgradeResult
</elementList>
<lastCommand>138</lastCommand>
<rtType></rtType>
<rtMainStatus></rtMainStatus>
<rtSubStatus></rtSubStatus>
<rtDailyOpen></rtDailyOpen>
<rtNoWorkingPeriod></rtNoWorkingPeriod
<rtFileToSend></rtFileToSend>
<rtOldFileToSend rtOldFileToSend>
<rtFileRejected></rtFileRejected>
<rtExpiryCD><rtExpiryCD>
<rtExpiryCA><rtExpiryCA>
<rtTrainingMode><rtTrainingMode>
<rtUpgradeResult><rtUpgradeResult>
where:
• rtType indicates the RT device type. *
• rtMainStatus indicates the RT main status. *
• rtSubStatus indicates the RT sub status. *
• rtDailyOpen = indicates the logical DAY OPENED logical condition (0=closed and 1=open).
• rtNoWorkingPeriod indicates whether a Z report must be performed or not (0=no and
1=yes).
• rtFileToSend indicates the number of files due to be sent to the tax authority.
• rtOldFileToSend indicates the number of files due to be sent to the tax authority but still
waiting on the printer after a configurable number of days (SET 15/25).
• rtFileRejected indicates the number of files rejected by the tax authority.
• rtExpiryCD indicates the device certificate expiry date in the yyyymmdd format.
• rtExpiryCA = indicates the tax authority communication certificate expiry date in the
yyyymmdd format.
• rtTrainingMode = indicates the mode. *
• rtUpgradeResult = indicates the last firmware update outcome. *
* See Communication Protocol document.
5.9.17 rebootWebServer
No attributes are required. Reboots the printer's embedded web server. directio_no_status query
string should be set to 1. The response is:
<response success="true" code="" status="2">
No additional information is provided.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 62 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.9.18 resetPrinter
The operator attribute is the only one required. This command will execute the following functions:
• Return the printer to the STATO REGISTRAZIONE state independent of the current state.
• Close any open management documents.
• Cancel any open commercial documents.
• Cancel any open direct invoices emitting two copies.
• Cancel any open box office tickets plus return the printer to the "SC. FISC. DOC. COMM" mode
• Unblock the keyboard that was previously blocked with the 1-055 native protocol command.
• Empty the keyboard buffer.
<resetPrinter operator="" />
5.9.19 setDate
Programs the fiscal printer date and time. It is only possible if no commercial documents have been
issued following a daily fiscal closure (DAY OPENED = False).
<setDate day="" month="" year="" hour="" minute="" />
where:
• day is either one or two digits. Leading zero is optional.
• month is either one or two digits. Leading zero is optional.
• year can be two or four digits.
• hour is represented in the 24-hour format and is either one or two digits. Leading zero is
optional.
• minute is either one or two digits. Leading zero is optional.
It is not possible to set the number of seconds.
5.9.20 setLogo
This command is used to perform SET 15 logo programming and can specify where graphic logos are
to be printed. When used in a printerCommand file, setLogo cannot be used to upload logos into
NVRAM. Please refer to the setLogo section in the printerNonFiscal chapter for an explanation of the
attributes (5.7.6 setLogo). Please note that only location and index are necessary and since base64
data is not supplied, the setLogo sub-element can be auto closed with />. The operator attribute is
also not required.
<setLogo location="" index="" />
The data attribute is obsolete and should be omitted.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 63 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.10 printerCommands
This file type permits multiple elements. The command set is the same as for printerCommand except
for the following elements which should not be used as they generate specific responses:
• authorizeSales.
• EFTPOSDailyClosure.
• EFTPOSGetCurrentTotal.
• getDate.
• getSerialNumber.
• queryContentByDate.
• queryContentByNumbers.
• rebootWebServer.
The response is the same as the queryPrinterStatus response.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 64 of 96
01/12/2023

| Epson Italia Spa  |                        | Development Guide  |     | FP 000 055 EN Rev. U  |     |
| ----------------- | ---------------------- | ------------------ | --- | --------------------- | --- |
| 5.11              | printerFiscalDocument  |                    |     |                       |     |

Epson RT fiscal printers can also emit two types of invoice (fatture). These sub-elements can be
divided into commands that are used to "manage" invoices and those that are used "inside" them.
printerFiscalDocument cannot be used with non-fiscal TM printers. When thermal paper is used, two
invoice copies are automatically printed. Modifiers are not supported.

Management commands:

| N   | Sub-element  |     | Description  |     |     |
| --- | ------------ | --- | ------------ | --- | --- |
Open direct invoice or
1  beginFiscalDocument
Request invoice based on last commercial document.
endFiscalDocument or
| 2   |     | Close invoice.  |     |     |     |
| --- | --- | --------------- | --- | --- | --- |
endFiscalReceipt

Neither endFiscalDocument nor endFiscalReceipt are required with invoices based on the last
commercial document.

Non-management commands:

Commands used with direct invoices:

| N                    | Sub-element  |                                 | Description  |     |     |
| -------------------- | ------------ | ------------------------------- | ------------ | --- | --- |
| 1  printRecItem      |              | Item sale.                      |              |     |     |
| 2  printRecItemVoid  |              | Cancel sale (Storno in Italy).  |              |     |     |
3  printRecItemAdjustment  Sale discount or surcharge. Modifiers are not supported.
| 4  printRecItemAdjustmentVoid  |     | Cancel sale discount.  |     |     |     |
| ------------------------------ | --- | ---------------------- | --- | --- | --- |
Additional header line (type 5), client line (type 6) or additional
5  printRecMessage  description line (type 4) in the body of the direct invoice or
trailer line (type 2).
Subtotal line cannot be included on invoices. This command can
6  printRecSubtotal  only be used to display the subtotal (option = 2). Since it would
normally be overwritten immediately, it is not usually used.
| 7  printRecSubtotalAdjustment  |     | Subtotal discount.         |     |     |     |
| ------------------------------ | --- | -------------------------- | --- | --- | --- |
| 8  printRecSubtotalAdjustVoid  |     | Cancel subtotal discount.  |     |     |     |
| 9  printRecTotal               |     | Send payment.              |     |     |     |
10  printBarCode  Insert barcode, QR code or Data Matrix code (both copies).

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 65 of 96
01/12/2023

| Epson Italia Spa  |     | Development Guide  |     |     | FP 000 055 EN Rev. U  |     |
| ----------------- | --- | ------------------ | --- | --- | --------------------- | --- |
Commands not used or supported with direct invoices:

| N   | Sub-element  |                  |         | Description          |                      |     |
| --- | ------------ | ---------------- | ------- | -------------------- | -------------------- | --- |
|     |              | Refunds  (Goods  | return  | or  reso  in  Italy  | are  not  supported  | in  |
1  PrintRecRefund  invoices. They are converted to corrections (storni).
Modifiers are not supported in invoices.
| 2  printRecRefundVoid        |     | Cancel refund or modifier.  |     |     |     |     |
| ---------------------------- | --- | --------------------------- | --- | --- | --- | --- |
| 3  printRecRefundAdjustment  |     | Alias of printRecRefund.    |     |     |     |     |
| 4  printGraphicCoupon        |     | Print graphic coupon.       |     |     |     |     |

Commands used with invoices based on the last commercial document:

| N  Sub-element  |     | Description  |     |     |     |     |
| --------------- | --- | ------------ | --- | --- | --- | --- |
1  printRecMessage  Insert additional header line or client line.

| 5.11.1  | Fiscal Document Response File  |     |     |     |     |     |
| ------- | ------------------------------ | --- | --- | --- | --- | --- |

Fiscal document responses only contain the two basic additional information entries – lastCommand
(see 3.11 Response Structure) and printerStatus). An example response message:

<response  success="true" code="" status="x">
<addInfo>
|     | <elementList>lastCommand,printerStatus</elementList>  |     |     |     |     |     |
| --- | ----------------------------------------------------- | --- | --- | --- | --- | --- |
<lastCommand>74</lastCommand>
<printerStatus>00110</printerStatus>
</addInfo>
</response>

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 66 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.11.2 Document Types
The following table illustrates the different document types and requests. Examples of each can be
found in the examples section.
documentType
N Sub type Description
Attribute Identifier
Apart from the additional header and/or client
Based on the
lines, only beginFiscalDocument is sent.
last
1 lastReceiptInvoice endFiscalDocument or endFiscalReceipt are
commercial
unnecessary since the whole emission is
document
automated.
Any additional header and/or client lines must be
sent first. Then after having opened a direct
invoice, printerFiscalReceipt sub-elements are
employed such as printRecItem, printRecTotal etc.
2 Direct directInvoice rather than the obsolete printFiscalDocumentLine
for example. Certain printerFiscalReceipt
commands are not used or supported (see above).
After payment, either endFiscalReceipt or
endFiscalDocument can be sent.
5.11.3 Direct Invoice Sub-Elements
The description limits are reduced from 38 to 37 characters. printRecTotal descriptions are not
included in the invoice but are sent to the display so the character limit is reduced to 20 characters.
printRecMessage is described below. printBarCode can be used to insert a barcode, QR code or Data
Matrix code (both copies).
5.11.4 beginFiscalDocument
The following XML line shows all the attributes for illustrative purposes:
<beginFiscalDocument operator="" documentType="" documentNumber="" />
where:
• documentType can be one of the two types illustrated in the above table. Set the attribute
based on the names shown in the appropriately named column of the above table.
• documentNumber starts from 0 and runs up to 99999. Depending on the printer configuration,
requests can be refused if numbers are not in sequence. Use zero if you wish the fiscal printer to
manage the invoice numbering. The printer automatically increments the invoice number
immediately after having emitted it. The documentNumber attribute can also be omitted – the
zero value will be assumed.
• documentAmount is obsolete.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 67 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.11.5 printRecMessage
Additional invoice header and client lines must be sent prior to beginFiscalDocument. This sub-
element can be used with both invoice types:
<printRecMessage operator="" messageType="" index="" message="" /> or
<printRecMessage operator="" messageType="4" message="" />
Where:
• messageType defines the row type:
o 2 = Trailer lines (after TOTALE EURO line). Direct invoices only.
o 4 = Additional description (in the body of the Direct invoice).
o 5 = Additional invoice header lines.
o 6 = Invoice client lines.
• index indicates the line number:
o Range 1 to 99 for trailer lines (type 2).
o No meaning for additional row type 4. The attribute can be omitted.
o Range 1 to 20 for invoice additional header lines (type 5).
o Range 1 to 5 for invoice client lines (type 6).
• font attribute is not necessary since the font is always normal.
• message represents the text to be inserted. The maximum lengths are as follows:
o Message type 4 = Max 37.
o Message types 2, 5 and 6 = Max 46.
Further characters are truncated.
Regarding the additional invoice header lines, the SET 25 "RIGHE INIZIO FATTURA" reserved space
setting on the fiscal printer must at least coincide with the index attribute setting. The default printer
setting is zero which effectively disables the insertion of type 5 lines even if the printer accepts the
printRecMessage sub-element without returning an error.
5.11.6 printBarCode
Just as for commercial documents, only one barcode, QR code or Data Matrix code can be handled
per invoice. The same code is inserted on both copies at the foot of the invoice after an eventual
graphic footer.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 68 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.11.7 endFiscalDocument
This sub-element is used to close direct invoices.
<endFiscalDocument operator="" />
operationType is obsolete.
5.11.8 Important Prerequisites
• Previous set-up of the fiscal printer is required.
• The option to emit an invoice based on a commercial document is only possible if the request
immediately follows a "printerFiscalReceipt" request. The invoice reports all the data present in
the previous commercial document apart from barcodes and payment descriptions.
• The invoice numbers must be greater than the last invoice number used. But it doesn't have to
be previous + 1, it could be previous + 5 for example. Alternatively, the value zero can be used
so that it is managed by the printer.
• Any additional headers and/or client lines must be sent before beginFiscalDocument.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 69 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.12 printerTicket
Epson RT fiscal printers can also emit box office tickets. The printer must be in shared mode whereby
it can emit both "titoli" and all the other document types. Shared mode is deactivated by default. If
you wish to emit "titoli", please contact Epson since to enable shared mode requires printer
intervention including the breaking of the fiscal seal (authorised technicians only). Box office tickets
can also contain multiple barcodes plus it is also possible to use common commands such as
openDrawer and displayText. Note that when emitting box office tickets, text can only be shown on
the top line of the display.
The relative sub-elements can be divided into commands that are used to "manage" box office tickets
and those that are used "inside" the individual ticket which consists of only a few commands when
compared to a commercial document. The operator attribute is not used. printerTicket cannot be
used with non-fiscal TM printers.
Management commands:
N Sub-element Description
1 enterTicket Switch to box office ticket mode.
2 beginTicket Open a new ticket.
3 endTicket Close ticket.
4 exitTicket Switch out of box office ticket mode to commercial document mode.
5 printTicketVoid Cancel ticket.
Non-management commands:
N Sub-element Description
1 printTicket One of two types of text line.
2 printBarCode Barcode, QR code or Data Matrix code.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 70 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.12.1 Ticket Response File
Responses contain the following additional information:
• lastCommand See 3.11 Response Structure.
• cpuRel.
• mfRel.
• mfStatus.
• fpStatus.
A basic response example:
<response success="true" code="" status="x">
<addInfo>
<elementList>lastCommand,cpuRel,mfRel,mfStatus,fpStatus</elementList>
<lastCommand>74</lastCommand>
<cpuRel>07.00</cpuRel>
<mfRel>04.3</mfRel>
<mfStatus>0</mfStatus>
<fpStatus>00110</fpStatus>
</addInfo>
</response>
5.12.2 enterTicket
Switches into box office ticket mode.
<enterTicket randomNum="" controlCode="" />
Where:
• randomNum equals a random number from 1 to 99.
• controlCode equals the four-digit control code. After having signed a non-disclosure agreement
(NDA), Epson can supply the instructions on how to calculate this code.
5.12.3 beginTicket
Opens a new box office ticket.
<beginTicket randomNum="" controlCode="" />
The attributes follow the same rules as for enterTicket.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 71 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.12.4 printTicket
Managed one of two different types of text line in box office tickets. The two types are "normal" or
"seal". Normal lines are those present in the ticket and saved in the Electronic Journal. Seal lines of
which there must be one per box office ticket are only included in the ticket. The printer returns an
error if a second seal line sub-element is received. All four fonts are supported.
<printTicket randomNum="" controlCode="" textType="R" font="1" text="" /> or
<printTicket randomNum="" controlCode="" textType="S" font="1" text="" />
Where:
• randomNum and controlCode follow the same rules as for enterTicket.
• textType equals one of two possible values:
o R = normal text line.
o S = Seal text line of which there can only be one per box office ticket.
• Text represents the text wording (up to 46 characters, further characters are truncated).
5.12.5 printTicketVoid
Cancels an open box office ticket. The printer remains in box office ticket mode.
<printTicketVoid randomNum="" controlCode="" />
The attributes follow the same rules as for enterTicket.
5.12.6 printBarCode
Barcodes, QR codes or Data Matrix codes in box office tickets use the same commands and rules as
described in the printerFiscalReceipt section 5.4.16 printBarCode. However, there is no limit to the
number of codes that can be included in a box office ticket. Codes that are received are added
immediately. The operator, randomNum and controlCode attributes are not required.
5.12.7 endTicket
Closes a box office ticket.
<endTicket randomNum="" controlCode="" />
The attributes follow the same rules as for enterTicket.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 72 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
5.12.8 exitTicket
Switches out of box office ticket mode to commercial document mode.
<exitTicket randomNum="" controlCode="" />
The attributes follow the same rules as for enterTicket.
5.13 ePOS-Print (for TM printers only)
Please see ePOS documentation since the XML format is almost the same. The main difference is the
name of the web service CGI file where the request is forwarded to:
• ePOS TM: service.cgi
• ePOS fiscal FpMate: fpmate.cgi
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 73 of 96
01/12/2023

| Epson Italia Spa  | Development Guide  | FP 000 055 EN Rev. U  |     |
| ----------------- | ------------------ | --------------------- | --- |
5.14  Aliases for Backward Compatibility

To aid the migration from the Windows EpsonFpMate version to the web service variant, the sub-
element and attribute naming conventions can be maintained. Minor differences are explained. Note
that directIO has a completely new format since the Active X / OCX software layer is not part of the
fpmate.cgi code. The following tables illustrate the relative aliases:

Sub-elements:

| N  fpmate.cgi Service Name  | Windows EpsonFpMate Alias     |     |     |
| --------------------------- | ----------------------------- | --- | --- |
| 1  printRecVoid             | printerVoidReceipt            |     |     |
| 2  printRecItemVoid         | printRecVoidItem              |     |     |
| 3  printFiscalDocument      | beginFiscalDocument (type 1)  |     |     |
| 4  printXZReport            | printZTotReport               |     |     |
| 5  queryContentByDate       | queryEjContent                |     |     |
| 6  queryContentByNumbers    | queryEjContentByNumbers       |     |     |

Attributes:

| N  fpmate.cgi Service Name  | Windows EpsonFpMate Alias           |     |     |
| --------------------------- | ----------------------------------- | --- | --- |
| 1  operator                 | Ope                                 |     |     |
| 2  message                  | Text (printRecMessage sub-element)  |     |     |
Text (Sale related sub-elements)
3  description
PaymentDescription
| 4  code             | Text (printBarCode sub-element)                  |     |     |
| ------------------- | ------------------------------------------------ | --- | --- |
| 5  data             | Text (printNormal and displayText sub-elements)  |     |     |
| 6  documentLine     | Text (printFiscalDocumentLine sub-element)       |     |     |
| 7  quantity         | Qty                                              |     |     |
| 8  unitPrice        | UnitCost                                         |     |     |
| 9  department       | Dep                                              |     |     |
| 10  justification   | Just                                             |     |     |
| 11  adjustmentType  | Type                                             |     |     |
| 12  messageType     | Type                                             |     |     |
| 13  paymentType     | Type                                             |     |     |
| 14  mode            | Type                                             |     |     |
| 15  option          | Type                                             |     |     |
| 16  amount          | Amount                                           |     |     |
Index
17  index
Num
| 18  font  | Font  |     |     |
| --------- | ----- | --- | --- |
Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 74 of 96
01/12/2023

| Epson Italia Spa            | Development Guide          | FP 000 055 EN Rev. U  |     |
| --------------------------- | -------------------------- | --------------------- | --- |
| N  fpmate.cgi Service Name  | Windows EpsonFpMate Alias  |                       |     |
Font

In addition, the following value aliases exist:
| 19  hRIFont  |     |     |     |
| ------------ | --- | --- | --- |
  A = FontA
  B = FontB
  C = FontC
| 20  Position  | Pos     |     |     |
| ------------- | ------- | --- | --- |
| 21  width     | Width   |     |     |
| 22  height    | Height  |     |     |
Hri

In addition, the following value aliases exist:

23  hRIPosition
  0 = DISABLED
  1 = ABOVE
  2 = BELOW
  3 = TWICE
| 24  codeType        | tipo                    |     |     |
| ------------------- | ----------------------- | --- | --- |
| 25  documentType    | Document (1 = Invoice)  |     |     |
| 26  documentNumber  | Number                  |     |     |
Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 75 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
6 Details of Fiscal ePOS-Print XML (Responses and Errors)
6.1 Description
The fpmate.cgi service responses contain a minimum of three parameters and depending on the
command may contain additional information. The first part of the response contains a <response
element tag with the following three attributes:
N Attribute Description
1 success true or false.
2 code String description. Usually empty; only filled during error conditions.
3 status Numeric identifier that follows the Epson ASB status codes as much as possible.
If additional information is to be provided, the <addInfo> sub-element tag will be present. It has no
attributes or data. It has as its first sub-element an <elementList> tag which contains as data a
comma delimited list of the remaining element tag names. elementList has no attributes. These
remaining elements contain data and generally have no attributes. Below is a successful commercial
document response example (sent after having processed endFiscalReceipt):
<response success="true" code="" status="2">
<addInfo>
<elementList>lastCommand,printerStatus,fiscalReceiptNumber,fiscalReceiptAmount,fiscalReceiptDate,
fiscalReceiptTime,receiptISODateTime,zRepNumber,serialNumber</elementList>
<lastCommand>74</lastCommand>
<printerStatus>00010</printerStatus>
<fiscalReceiptNumber>2</fiscalReceiptNumber>
<fiscalReceiptAmount>1,00</fiscalReceiptAmount>
<fiscalReceiptDate>21/04/2023</fiscalReceiptDate>
<fiscalReceiptTime>11:35</fiscalReceiptTime>
<receiptISODateTime>20230421T113500</receiptISODateTime>
<zRepNumber>39</zRepNumber>
<serialNumber>99IEB004001</serialNumber>
</addInfo>
</response>
The library presents the responses in an onreceive function containing three arrays and the XML:
N Array name Description
1 res Contains success, code and status.
2 tag_list_names Contains the additional info parameter list.
Contains the additional info parameters in a hash array. For
3 add_info
example, use add_info.printerStatus to determine printer status.
4 res_add Contains all the XML.
Please see the html/JavaScript example files for reference.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 76 of 96
01/12/2023

| Epson Italia Spa  |                                                 |     | Development Guide  |     |     | FP 000 055 EN Rev. U  |     |     |     |
| ----------------- | ----------------------------------------------- | --- | ------------------ | --- | --- | --------------------- | --- | --- | --- |
| 6.2               | Success, Code and Status Cross Reference Table  |     |                    |     |     |                       |     |     |     |

| Success  |     | Code  |     | Status  |     | Comments  |     |     |     |
| -------- | --- | ----- | --- | ------- | --- | --------- | --- | --- | --- |
2 (RT) or
True  Always null  ASB bit value table  Successful elaboration.
(TM)
|     | NO_DATA       |     |     |     | Empty HTTP POST SOAP request.  |     |     |     |     |
| --- | ------------- | --- | --- | --- | ------------------------------ | --- | --- | --- | --- |
|     | NO_RAM        |     |     |     | Printer out of RAM memory.     |     |     |     |     |
|     | PARSER_ERROR  |     |     |     | Malformed XML file.            |     |     |     |     |
fpmate.cgi service fiscal firmware
|     |            |     |     |     | intercommunication  |          |                | timeout  |       |
| --- | ---------- | --- | --- | --- | ------------------- | -------- | -------------- | -------- | ----- |
|     | LAN_ERROR  |     |     |     | during              | initial  | communication  |          |       |
|     |            |     |     |     | phase               | (before  |                | XML      | line  |
processing).
fpmate.cgi service fiscal firmware
|     | LAN_TIME_OUT  |     |     |     | intercommunication  |     |     | timeout  |     |
| --- | ------------- | --- | --- | --- | ------------------- | --- | --- | -------- | --- |
during XML line processing.
| False  |               |     | Always = 0  |     | Fiscal          | firmware  | did      | not  respond  |     |
| ------ | ------------- | --- | ----------- | --- | --------------- | --------- | -------- | ------------- | --- |
|        | FP_NO_ANSWER  |     |             |     | to  fpmate.cgi  |           | service  | command       |     |
within timeout.
|     |     |     |     |     | TM  "Connection  |     | reset  | by  | peer"  |
| --- | --- | --- | --- | --- | ---------------- | --- | ------ | --- | ------ |
TM_NO_ANSWER/OFF_LINE
error or timeout.
Empty or non-existent secondary
CONFIGURATION_FILE_ERROR
devices XML configuration file.
|     |     |     |     |     | XML  file  | does      | not  | contain    | the  |
| --- | --- | --- | --- | --- | ---------- | --------- | ---- | ---------- | ---- |
|     |     |     |     |     | minimum    | elements  |      | necessary  |      |
INCOMPLETE FILE
|     |     |     |     |     | (missing  | endFiscalReceipt  |     |     | for  |
| --- | --- | --- | --- | --- | --------- | ----------------- | --- | --- | ---- |
example).
|     |                        |     |     |     | Unknown  | or             | misplaced  |     | sub-    |
| --- | ---------------------- | --- | --- | --- | -------- | -------------- | ---------- | --- | ------- |
|     | Non valid XML command  |     |     |     | element  | (endNonFiscal  |            |     | in  an  |
invoice for example).
Problem due to cover open,
False  EPTR_REC_EMPTY  Always 3  printer offline or no paper roll
loaded.
Problem due to fiscal printer at
the native communication level.
|        |                |     | Native fiscal        |     | For example, discount amount =      |     |     |     |     |
| ------ | -------------- | --- | -------------------- | --- | ----------------------------------- | --- | --- | --- | --- |
|        |                |     | protocol error code  |     | 0. For a complete list of possible  |     |     |     |     |
| False  | PRINTER ERROR  |     |                      |     |                                     |     |     |     |     |
|        |                |     | (except codes 2      |     | errors, please refer to the         |     |     |     |     |
|        |                |     | and 3)               |     | "Communication Protocol"            |     |     |     |     |
document and the "A.PDU Errors"
chapter.
False  EFT_POS_ERROR  Always = 38  Electronic payment error.
Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 77 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
Success Code Status Comments
JavaScript library ontimeout
event or HTTP error.
False FP_NO_ANSWER_NETWORK Always = 0 For example:
HTTP 404 – No page found or
network error.
False incomplete XML commands Always = 0 Deprecated
TM printer out of paper for
False TM_OFF_LINE 0x80000001
example.
GENERIC For future use.
6.3 printerStatus and fpStatus
The fiscalprint.js JavaScript library contains a commented out decodeFpStatus function that could be
used to decode the five-byte printerStatus / fpStatus codes into a human readable format.
The "Communication Protocol" document also contains a table that indicates the meaning of each
possible value. It can be found under the section entitled "H1=1; H2=074 – GET PRINTER STATUS"
(STATUS Field table).
6.4 Parsing Errors
The fpmate.cgi service performs XML validation checks and will respond immediately if a parser error
is detected. Below is an example response:
<response success="false" code="PARSER ERROR" status="0">
</response>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 78 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
6.5 Command Errors
The fpmate.cgi service performs command validation checks and will respond immediately if a
command error is detected. A typical error could be an illegal quantity or amount. Below is an
example response when quantity is zero:
<response success="false" code="PRINTER ERROR" status="21">
<addInfo>
<elementList>lastCommand,printerStatus</elementList>
<lastCommand>80</lastCommand>
<printerStatus>00100</printerStatus>
</addInfo>
</response>
If a sub-element name is misspelt or a sub-element relevant in one type of file is placed in a different
type of file where it is not supported, the non-valid XML command response is returned (without
additional information and status 0):
<response success="false" code="non valid XML command" status="0">
</response>
6.6 Incomplete or empty files
The fpmate.cgi service returns an "INCOMPLETE FILE" response message if endFiscalReceipt is
missing for example:
<response success="false" code=" INCOMPLETE FILE" status="0">
</response>
6.7 Secondary Printer Errors
In addition to the above errors, if the printer (where fpmate.cgi resides) is unable to communicate
with the secondary printer, an appropriate error is returned. Below is an example response:
<response success="false" code="LAN ERROR" status="0">
</response>
6.8 fpmate.cgi Service Timeout
The fiscal firmware did not respond to the fpmate.cgi service command within the timeout period.
Could be due to a long print-out such as bulk reprinting.
<response success="false" code="FP_NO_ANSWER" status="0">
</response>
This error can be simulated by activating the XON-XOFF protocol on the fiscal printer (SET 14/35).
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 79 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
6.9 XMLHTTP Request Timeouts
If no response arrives from the fpmate.cgi service, an onerror function is called. Each browser
responds in its own way with its own timeout setting and xhr.status value. The table below illustrates
some major browsers behaviour.
N Browser Timeout xhr.status
1 Internet Explorer 8 40 seconds 12029
2 Mozilla Firefox 15 seconds 0
3 iPad Safari 75 seconds 0
Software developers can still use their own timers, if necessary, by setting the timeout argument in
the send method. Below is an example response:
<response success="false" code="FP_NO_ANSWER_NETWORK" status="0">
</response>
This error can be simulated by disabling the Ethernet port on the fiscal printer for example (SET 19
CONNESSIONE set to NON CONNESSO).
6.10 Responses when Printer Offline
If the cover is open or no paper is in the printer, the fpmate.cgi service returns an appropriate error.
Below is an example response:
<response success="false" code="EPTR_REC_EMPTY" status="3">
<addInfo>
<lastCommand>88</lastCommand>
<printerStatus>30110</printerStatus>
</addInfo>
</response>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 80 of 96
01/12/2023

| Epson Italia Spa  | Development Guide  |     |     | FP 000 055 EN Rev. U  |     |     |
| ----------------- | ------------------ | --- | --- | --------------------- | --- | --- |
6.11  Printer Power Supply Interruption

Power supply interruption whilst there  Power supply interruption during fpmate.cgi fiscal
are no requests for the printer  firmware communication exchanges
The fpmate.cgi service executes on the fly using static
|     | memory  | and  cannot  | recover  | from  | a  power  | failure.  |
| --- | ------- | ------------ | -------- | ----- | --------- | --------- |
Regardless of whether the service is used or not, if local
|     | printing     | was  in   | progress,  | the  fiscal     | printer  | upon  |
| --- | ------------ | --------- | ---------- | --------------- | -------- | ----- |
|     | restoration  | performs  |            | the  following  | (except  | for   |
management documents):

•  Cuts the paper.
•  Prints a power interruption message.
| No effect.                                  | •   | Prints again up to the same point.  |     |     |     |     |
| ------------------------------------------- | --- | ----------------------------------- | --- | --- | --- | --- |
| After power is restored to the printer the  |     |                                     |     |     |     |     |
system is ready as before.  This behaviour is not suitable when using this library. It is
only suitable when employing the previous generation of
Epson drivers or the POS keyboard. Most probably, no
|     | response  | will arrive at the  |     | browser  and  | the  | XMLHTTP  |
| --- | --------- | ------------------- | --- | ------------- | ---- | -------- |
request will timeout. Since in most cases the fpmate.cgi
|     | service  | automatically  | performs  | a  printer  | reset  | when  a  |
| --- | -------- | -------------- | --------- | ----------- | ------ | -------- |
request arrives, it is only necessary to send the same
request again after the timeout has elapsed. The original
document will be cancelled and will not be added to the
daily totals.

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 81 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
7 Fiscal-ePOS-Print API
The JavaScript library (filename fiscalprint.js) provides an interface for communicating with the
fpmate.cgi service. As of the date of this document the latest version is 2.2.0. The library has the
following key components:
Component Code Description
Constructors epson.fiscalPrint Initializes an ePOS-Print XML Builder object.
Sends a message adding SOAP header. Up to seven
arguments can be passed with the first two being
compulsory:
1. URL with or without query string.
2. data (payload).
3. timeout (expressed in milliseconds).
Methods send
4. callMode (async or sync).
5. authMode (basic or digest). *
6. username (basic authMode only).
7. password (basic authMode only).
If timeout is not specified, 0 (no timeout) is assumed.
If callMode is not specified async is assumed.
onreceive Response message event.
Properties
onerror Communication error event.
* basic authMode only applies to the RT Server. digest only applies to standalone RT models.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 82 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
7.1 Practical Usage
• The first step is to insert the script line at the head of the HTML page:
<script type="text/javascript" src="fiscalprint.js"></script>
• Let’s create a queryPrinterStatus (RT Status) request. Firstly, we place the request in a
variable:
var data_to_send = '<printerCommand>\n' +
'\t<queryPrinterStatus operator="1" statusType="1" />\n' +
'</printerCommand>\n';
• Instantiate the ePOS request:
var epos = new epson.fiscalPrint();
• Place the onreceive code first:
epos.onreceive = function (res, tag_list_names, add_info, res_add) {
Place any code here to manage the responses.
} // end onReceive
• Place the onerror code after:
epos.onerror = function () {
Place any code here to manage errors. XMLHTTP request timeouts fire this event as well as
HTTP errors. Printer errors on the other hand use onreceive.
} // end onError
• Set the desired library timeout in milliseconds:
var timeout = 10000; // Ten seconds.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 83 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
• Now we can send the request:
epos.send(window.location.protocol + "//" + window.location.hostname + "/cgi-bin/fpmate.cgi",
data_to_send, timeout);
or with query string:
epos.send(window.location.protocol + "//" + window.location.hostname + "/cgi-bin/fpmate.cgi"
+ "?devid=cucina&timeout=10000", data_to_send, timeout);
or in synchronous mode:
epos.send(window.location.protocol + "//" + window.location.hostname + "/cgi-bin/fpmate.cgi",
data_to_send, timeout, "sync");
or with digest authentication:
epos.send(window.location.protocol + "//" + window.location.hostname + "/cgi-bin/fpmate.cgi",
data_to_send, timeout, "async", "digest");
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 84 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
8 UTF-8 Encoding and Character Escaping
The JavaScript and/or HTML files should be UTF-8 encoded since each request will have the following
first line automatically inserted by the library:
<?xml version="1.0" encoding="utf-8" ?>
Italian Epson printers including fiscal variants use OEM codepage-437. The UTF-8 and code page
standard ASCII characters are the same. However, non-standard characters such as grave accent "è"
are represented by different codes. The fpmate.cgi service automatically converts the following non-
standard characters from UTF-8 to OEM CP-437 and vice-versa:
Ä ä à â á
Ç ç
É è é ê ë
ì ï î í
Ö ò ô ö ó
Ü ù ü û ú
ÿ
ñ Ñ
£ / € *
° (degree symbol)
* The pound sign in certain cases automatically displays or prints the Euro symbol.
The following characters are supported from fpmate.cgi version 1.043:
½ ¼ « » Φ φ ≥ ≤ ÷ ≈
The Euro symbol can be both printed and displayed. In all cases the fiscal printer SET 15/16 value
must be set to the default of 156.
The use of other non-standard characters could have undesirable effects. Graphic symbols and the
following characters are not supported:
å Å æ Æ ¢ ¥ ₧ ƒ ª º ¿ ⌐ ¬ ¡ α ß Γ π Σ σ µ τ Θ Ω δ ∞ ε ∩ ≡ ± ⌠ ⌡ ∙ · √ ⁿ ² NBSP
In addition, the following characters must be represented with the appropriate HTML codes:
Character HTML Escape Code
< &lt;
> &gt;
& &amp;
" &quot;
' &apos;
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 85 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
9 Automatic Programming
Before processing certain types of XML file, the fpmate.cgi service reads and sets some fiscal printer
parameters.
9.1 printerFiscalReceipt, printerNonFiscal, printerFiscalReport and
printerFiscalDocument File Types
The following sequence is used:
1. Sends reset command (closes any open document or other non-ready condition).
2. Reads SET 14/29 JAVAPOS-UPOS flag.
3. If JAVAPOS-UPOS mode is deactivated (value zero), it activates it.
4. Programs SET 14/11 flag to 1 (paper low warning on request).
5. Programs SET 14/27 flag to 0 (ACK off).
6. Processes XML file.
7. if the original JAVAPOS-UPOS mode was deactivated, the setting is restored (Flag SET 14/29
set to zero).
9.2 printerCommand and printerCommands File Type
1. Programs SET 14/11 flag to 1 (paper low warning on request).
2. Programs SET 14/27 flag to 0 (ACK off).
3. Processes XML file.
9.3 printerTicket
No preprograming is performed.
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 86 of 96
01/12/2023

| Epson Italia Spa  | Development Guide  | FP 000 055 EN Rev. U  |     |
| ----------------- | ------------------ | --------------------- | --- |
10  Native Command Cross Reference

| XML Element  Native Command(s)  |                  |     |     |
| ------------------------------- | ---------------- | --- | --- |
| authorizeSales                  | 1-084            |     |     |
| beginFiscalDocument             | 1-052 and 1-089  |     |     |
| beginFiscalReceipt              | 1-085            |     |     |
| beginNonFiscal                  | 1-063            |     |     |
| beginTraining                   | 4-014            |     |     |
| clearText                       | 1-062            |     |     |
| displayText                     | 1-062            |     |     |
| EFTPOSDailyClosure              | 1-139            |     |     |
| EFTPOSGetCurrentTotal           | 1-139            |     |     |
| endFiscalDocument               | 1-087            |     |     |
| endFiscalReceipt                | 1-087            |     |     |
| endNonFiscal                    | 1-065            |     |     |
| endTraining                     | 4-014            |     |     |
| getDate                         | 4-201            |     |     |
| getSerialNumber                 | 1-138 and 3-217  |     |     |
| openDrawer                      | 1-050            |     |     |
| printBarCode                    | 1-075            |     |     |
| printContentByDate              | 3-103            |     |     |
| printContentByNumbers           | 3-104            |     |     |
| printDuplicateReceipt           | 1-047            |     |     |
| printGraphicCoupon              | n/a              |     |     |
| printNormal                     | 1-064            |     |     |
printRecCash  1-031, 1-032, 1-039 and 1-040
| printRecItem                | 1-080            |     |     |
| --------------------------- | ---------------- | --- | --- |
| printRecItemAdjustment      | 1-083 and 1-090  |     |     |
| printRecItemAdjustmentVoid  | 1-027            |     |     |
| printRecItemVoid            | 1-027 and 1-082  |     |     |
| printRecLotteryID           | 1-135            |     |     |
| printRecMessage             | 1-078            |     |     |
| printRecRefund              | 1-081 and 1-090  |     |     |
| printRecRefundAdjustment    | 1-081 and 1-090  |     |     |
| printRecRefundVoid          | 1-027            |     |     |
| printRecSubtotal            | 1-086            |     |     |
| printRecSubtotalAdjustment  | 1-083            |     |     |
| printRecSubtotalAdjustVoid  | 1-027            |     |     |
| printRecTotal               | 1-084            |     |     |
| printRecVoid                | 1-028            |     |     |
Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 87 of 96
01/12/2023

| Epson Italia Spa                | Development Guide  | FP 000 055 EN Rev. U  |     |
| ------------------------------- | ------------------ | --------------------- | --- |
| XML Element  Native Command(s)  |                    |                       |     |
| printXReport                    | 2-001              |                       |     |
| printXZReport                   | 3-002              |                       |     |
| printZReport                    | 3-001              |                       |     |
| queryContentByDate              | 3-103              |                       |     |
| queryContentByNumbers           | 3-104              |                       |     |
| queryPrinterStatus              | 1-074 and 1-138    |                       |     |
| resetPrinter                    | 1-088              |                       |     |
| setDate                         | 4-001              |                       |     |
| setLogo                         | 4-015              |                       |     |

Epson ePOS fiscal print solution         Fiscal printer development guide  CONFIDENTIAL Page 88 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
11 XML Examples
11.1 Commercial Document
<printerFiscalReceipt>
<displayText operator="1" data="Message on customer display" />
<printRecMessage operator="1" messageType="1" index="1" font="1" message="First Additional Header Row Type
1" />
<printRecMessage operator="1" messageType="1" index="2" font="1" message="Second Additional Header Row
Type 1" />
<beginFiscalReceipt operator="1" />
<printRecMessage operator="1" messageType="4" message="First Additional Row Type 4" />
<printRecItem operator="1" description="PANINO" quantity="1" unitPrice="6,00" department="1" justification="1" />
<printRecMessage operator="1" messageType="4" message="Second Additional Row Type 4" />
<printRecItem operator="1" description="Selling Item 2 VAT 22%" quantity="1,234" unitPrice="10,00"
department="1" justification="1" />
<printRecItemVoid operator="1" description="Void selling Item 2" quantity="1,234" unitPrice="10,00"
department="1" justification="1" />
<printRecItem operator="1" description="Selling Item 3 VAT 22%" quantity="2,50" unitPrice="100,17"
department="1" justification="1" />
<printRecMessage operator="1" messageType="4" message="Third Additional Row Type 4" />
<printRecMessage operator="1" messageType="7" message="123456789" comment="Customer Id" />
<printRecItem operator="1" description="Selling Item 4 VAT 10%" quantity="12,13" unitPrice="216,17"
department="2" justification="2" />
<printRecItemAdjustment operator="1" description="Discount applied to the product" adjustmentType="0"
amount="123,45" justification="2" />
<printRecMessage operator="1" message="First Additional Row Type 2" messageType="2" index="1" font="1" />
<printRecMessage operator="1" message="Second Additional Row Type 2" messageType="2" index="2" font="1" />
<printRecMessage operator="1" message="First Additional Row Type 3" messageType="3" index="1" font="1" />
<printRecMessage operator="1" message="Second Additional Row Type 3" messageType="3" index="2" font="1" />
<printRecItem operator="1" description="Selling Item 5 4%" quantity="12,13" unitPrice="216,17" department="3"
justification="2" />
<printRecSubtotalAdjustment operator="1" description="Discount applied to the subtotal" adjustmentType="1"
amount="300,12" justification="2" />
<printRecSubtotal operator="1" option="1" />
<printBarCode operator="1" position="10" width="2" height="66" hRIPosition="3" hRIFont="C" codeType="CODE39"
code="0123456789" />
<printRecTotal operator="1" description="Payment in cash" payment="0" paymentType="0" index="1"
justification="2" />
<displayText operator="1" data="Message on customer display" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
11.2 Commercial Document with Lottery Code
<printerFiscalReceipt>
<displayText operator="1" data="Message on customer display" />
<beginFiscalReceipt operator="1" />
<printRecItem operator="1" description="PANINO" quantity="1" unitPrice="6,00" department="1" justification="1" />
<printRecLotteryID operator="1" code="ABCDEFGN" />
<printRecTotal operator="1" description="Payment in cash" payment="0" paymentType="0" index="1"
justification="2" />
<displayText operator="1" data="Message on customer display" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 89 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
11.3 Commercial Document with Personal Tax Code (Codice Fiscale)
<printerFiscalReceipt>
<displayText operator="1" data="Message on customer display" />
<beginFiscalReceipt operator="1" />
<printRecItem operator="1" description="PANINO" quantity="1" unitPrice="6,00" department="1" justification="1" />
<directIO command="1061" data="01ABCDEF12G34H567S" comment="Operatore 01 and Tax Code (Codice
Fiscale) ABCDEF12G34H567S" />
<printRecTotal operator="1" description="Payment in cash" payment="0" paymentType="0" index="1"
justification="2" />
<displayText operator="1" data="Message on customer display" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
11.4 Commercial Document with Deposit Deduction (Acconto)
<printerFiscalReceipt>
<displayText operator="1" data="Message on customer display" />
<beginFiscalReceipt operator="1" />
<printRecItem operator="1" description="TELEVISION" quantity="1" unitPrice="650" department="1"
justification="1" />
<printRecItemAdjustment operator="1" description="DEPOSIT ADJUSTMENT" adjustmentType="10" amount="100"
department="1" justification="1" />
<printRecTotal operator="1" description="Payment Bancomat" payment="550" paymentType="2" index="1"
justification="1" />
<displayText operator="1" data="Message on customer display" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
11.5 Commercial Document with Free of Charge Deduction (Omaggio)
<printerFiscalReceipt>
<displayText operator="1" data="Message on customer display" />
<beginFiscalReceipt operator="1" />
<printRecItem operator="1" description="ROUTER WI-FI" quantity="1" unitPrice="650" department="1"
justification="1" />
<printRecItemAdjustment operator="1" description="FREE OF CHARGE ADJUSTMENT" adjustmentType="11"
amount="100" department="1" justification="1" />
<printRecTotal operator="1" description="Payment Bancomat" payment="550" paymentType="2" index="1"
justification="1" />
<displayText operator="1" data="Message on customer display" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
11.6 Commercial Document with Single-use Voucher (Buono Monouso)
<printerFiscalReceipt>
<displayText operator="1" data="Message on customer display" />
<beginFiscalReceipt operator="1" />
<printRecItem operator="1" description="WATER FILTERS" quantity="12" unitPrice="4" department="1"
justification="1" />
<printRecItemAdjustment operator="1" description="SINGLE-USE VOUCHER" adjustmentType="12" amount="10"
department="1" justification="1" comment="Voucher for specific VAT or Nature" />
<printRecTotal operator="1" description="Payment Bancomat" payment="38" paymentType="2" index="1"
justification="1" />
<displayText operator="1" data="Message on customer display" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 90 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
11.7 E-Receipt (Scontrinosmart) Commercial Document
<printerFiscalReceipt>
<displayText operator="1" data="Message on customer display" />
<directIO command="1133" data="010102" comment="Operator 01, E-Receipt digital only and next doc only" />
<directIO command="1132" data="0101pippo@gmail.com
" comment="Operator 01, e-mail customer type and e-mail address padded with 241 spaces" />
<beginFiscalReceipt operator="1" />
<printRecItem operator="1" description="WATER FILTERS" quantity="12" unitPrice="4" department="1"
justification="1" />
<printRecTotal operator="1" description="Payment Bancomat" payment="48" paymentType="2" index="1"
justification="1" />
<displayText operator="1" data="Message on customer display" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
11.8 EFT-POS Online Payment and Commercial Document
a. EFT-POS Online Payment
<printerCommand>
<authorizeSales operator="1" amount="1,23" />
</printerCommand>
b. Commercial Document:
<printerFiscalReceipt>
<printRecItem operator ="1" description="Selling Item 1 Dep 1" quantity="1" unitPrice="1,23"
department="1" justification="1" />
<printRecMessage operator="1" messageType="8" index="1" font="1" clearEFTPOSBuffer="0" message="" />
<printRecTotal operator ="1" description="CARTA DI CREDITO" payment="1,23" paymentType="2" index="3"
justification="1" />
<displayText operator="1" data="Customer Display Comm Doc EFT-POS" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
c. Retailer Copy with EFT-POS Buffered Lines Erasure:
<printerNonFiscal>
<printRecMessage operator="1" messageType="1" index="1" font="1" message="COPIA ESERCENTE" />
<beginNonFiscal operator="1" />
<printRecMessage operator="1" messageType="8" clearEFTPOSBuffer="0" />
<printRecMessage operator="1" messageType="8" clearEFTPOSBuffer="1" />
<endNonFiscal operator="1" />
</printerNonFiscal>
d. Alternative with Just EFT-POS Buffered Lines Erasure:
<printerCommand>
<directIO command="1078" data="0180111 " comment="EFT-POS buffered
lines erasure" />
</printerCommand>
11.9 Z Report (Daily Closure)
<printerFiscalReport>
<displayText operator="1" data="Message on customer display" />
<printZReport operator="1" timeout="30000" />
</printerFiscalReport>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 91 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
11.10 Management Document with Bar Codes
<printerNonFiscal>
<displayText operator="1" data="Message on customer display" />
<beginNonFiscal operator="1" />
<printNormal operator="1" font="1" data="Management Document Row N. 1 Font 1" />
<printNormal operator="1" font="2" data="Management Document Row N. 2 Font 2" />
<printNormal operator="1" font="3" data="Management Document Row N. 3 Font 3" />
<printBarCode operator="1" position="901" width="2" height="66" hRIPosition="1" hRIFont="A" codeType="CODE39"
code="0123456789" />
<printNormal operator="1" font="4" data="Management Document Row N. 4 Font 4" />
<displayText operator="1" data=" Message on customer display" />
<printNormal operator="1" font="1" data="Management Document Row N. 5 Font 1" />
<printNormal operator="1" font="2" data="Management Document Row N. 6 Font 2" />
<printNormal operator="1" font="3" data="Management Document Row N. 7 Font 3" />
<printBarCode operator="1" position="901" width="2" height="66" hRIPosition="ABOVE" hRIFont="B"
codeType="CODE128" code="{A0123456789" />
<printNormal operator="1" font="4" data="Management Document Row N. 8 Font 4" />
<displayText operator="1" data=" Message on customer display" />
<endNonFiscal operator="1" />
</printerNonFiscal>
11.11 Direct IO Command
<printerCommand>
<directIO command="4005" data="012200" comment="Set VAT group 1 to 22%" />
</printerCommand>
11.12 Commercial Document with Graphic Coupon
<printerFiscalReceipt>
<printRecMessage operator="1" message="First Additional Header Row Type 1" messageType="1" index="1"
font="1" />
<beginFiscalReceipt operator="1" />
<printRecItem operator="1" description="Selling Item 1 VAT 10%" quantity="1" unitPrice="100,00" department="2"
justification="1" />
<printRecMessage operator="1" message="Second Additional Row Type 4" messageType="4" index="1" />
<printRecItem operator="1" description="Selling Item 2 VAT 22%" quantity="1,234" unitPrice="100,00"
department="1" justification="1" />
<printRecMessage operator="1" message="First Additional Row Type 2" messageType="2" index="1" font="1" />
<printRecMessage operator="1" message="First Additional Row Type 3" messageType="3" index="1" font="1" />
<printRecItem operator="1" description="Selling Item 5 22%" quantity="12,13" unitPrice="216,17" department="1"
justification="2" />
<printRecSubtotalAdjustment operator="1" description="Discount applied to the subtotal" adjustmentType="0"
amount="300,12" department="3" justification="2" />
<printRecSubtotal operator="1" option="1" />
<printBarCode operator="1" position="901" width="2" height="66" hRIPosition="3" hRIFont="A" codeType="CODE39"
code="01234567ABCDEF" />
<printRecTotal operator="1" description="Payment in cash" payment="0" paymentType="0" index="1"
justification="2" />
<printGraphicCoupon operator="1" graphicFormat="R" comment="prints HELLO THERE"
>SEVMTE8NClRIRVJF</printGraphicCoupon>
<displayText operator="1" data="Customer Display Commercial Document" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 92 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
11.13 Management Document with Bar Codes
<printerNonFiscal>
<beginNonFiscal operator="1" />
<printNormal operator="1" font="1" data="Management Document Row N. 1 Font 1" />
<printNormal operator="1" font="1" data="" comment="Add blank line (whitespace)" />
<printNormal operator="1" font="1" data="Barcode System CODE39" />
<printBarCode operator="1" position="900" width="2" height="66" hRIPosition="2" hRIFont="A" codeType="CODE39"
code="0123456789ABCD" />
<printNormal operator="1" font="1" data="" comment="Add blank line (whitespace)" />
<printNormal operator="1" font="2" data="Management Document Row N. 2 Font 2" />
<printNormal operator="1" font="3" data="Management Document Row N. 3 Font 3" />
<printNormal operator="1" font="1" data="" comment="Add blank line (whitespace)" />
<printNormal operator="1" font="1" data="Barcode System CODE93" />
<printBarCode operator="1" position="901" width="2" height="66" hRIPosition="1" hRIFont="A" codeType="CODE93"
code="0123456789ABCD" />
<printNormal operator="1" font="1" data="" comment="Add blank line (whitespace)" />
<printNormal operator="1" font="4" data="Management Document Row N. 4 Font 4" />
<printNormal operator="1" font="1" data="Management Document Row N. 5 Font 1" />
<printNormal operator="1" font="2" data="Management Document Row N. 6 Font 2" />
<printNormal operator="1" font="1" data="" comment="Add blank line (whitespace)" />
<printNormal operator="1" font="1" data="Barcode System CODE128 CODE A" />
<printBarCode operator="1" position="902" width="2" height="66" hRIPosition="0" hRIFont="A"
codeType="CODE128" code="{A0123456789ABCD" />
<printNormal operator="1" font="1" data="" comment="Add blank line (whitespace)" />
<printNormal operator="1" font="3" data="Management Document Row N. 7 Font 3" />
<printNormal operator="1" font="1" data="" comment="Add blank line (whitespace)" />
<printNormal operator="1" font="1" data="Barcode System CODE128 CODE B" />
<printBarCode operator="1" position="0" width="2" height="66" hRIPosition="1" hRIFont="A" codeType="CODE128"
code="{B0123456789ABCD" />
<printNormal operator="1" font="1" data="" comment="Add blank line (whitespace)" />
<printNormal operator="1" font="4" data="Management Document Row N. 8 Font 4" />
<displayText operator="1" data="Customer Display Printed Non Fisc Doc" />
<printNormal operator="1" font="1" data="" />
<printNormal operator="1" font="1" data="Barcode System CODE128 CODE C" />
<printBarCode operator="1" position="123" width="2" height="66" hRIPosition="3" hRIFont="A"
codeType="CODE128" code="{C01234567890123" />
<displayText operator="1" data="Customer Display Management Document" />
<endNonFiscal operator="1" />
</printerNonFiscal>
11.14 Management Document with Graphic Coupon
<printerNonFiscal>
<beginNonFiscal operator="1" />
<printNormal operator="1" font="1" data="COUPON PRINTING …" />
<printGraphicCoupon operator="1" graphicFormat="B" >askjdhasdjhkjasd………………./=</printGraphicCoupon>
<printNormal operator="1" font="1" data=" COUPON PRINTED" />
<endNonFiscal operator="1" />
</printerNonFiscal>
11.15 Fiscal Document Invoice) Based on Last Commercial Document
<printerFiscalDocument>
<printRecMessage operator="1" message="First Add Header Row Type 5" messageType="5" index="1" />
<printRecMessage operator="1" message="First Add Header Row Type 5" messageType="5" index="2" />
<printRecMessage operator="1" message="First Client Row Type 6" messageType="6" index="1" />
<printRecMessage operator="1" message="Second Client Row Type 6" messageType="6" index="2" />
<beginFiscalDocument operator="1" documentType="lastReceiptInvoice" documentNumber="0" />
<displayText operator="1" data="Customer Display Emitted Last Com Doc" />
</printerFiscalDocument>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 93 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
11.16 Direct Fiscal Document (Invoice)
<printerFiscalDocument>
<printRecMessage operator="1" message="First Add Header Row Type 5" messageType="5" index="1" font="1" />
<printRecMessage operator="1" message="First Add Header Row Type 5" messageType="5" index="2" font="1" />
<printRecMessage operator="1" message="First Client Row Type 6" messageType="6" index="1" font="1" />
<printRecMessage operator="1" message="Second Client Row Type 6" messageType="6" index="2" font="1" />
<beginFiscalDocument operator="1" documentType="directInvoice" documentNumber="0" />
<printRecItem operator="1" description="Selling Item 1 22%" quantity="22,11" unitPrice="1,333" department="1"
justification="2" />
<printRecTotal operator="1" description="Payment by cheque" payment="300,00" paymentType="1"
justification="2" />
<displayText operator="1" data="Customer Display Emit Direct Invoice" />
<endFiscalDocument operator="1" />
</printerFiscalDocument>
11.17 printContentByDate – Must be Logged in
<printerCommand>
<printContentByDate operator="1" dataType="0" fromDay="24" fromMonth="1" fromYear="2023" toDay="21"
toMonth="4" toYear="2023" />
</printerCommand>
11.18 printContentByNumbers – Must be Logged in
<printerCommand>
<printContentByNumbers operator="1" dataType="0" day="5" month="4" year="23" fromNumber="3" toNumber="7"
/>
</printerCommand>
11.19 queryContentByDate – Must be Logged in
<printerCommand>
<queryContentByDate operator="1" dataType="0" fromDay="6" fromMonth="4" fromYear="2023" toDay="6"
toMonth="4" toYear="2023" />
</printerCommand>
11.20 queryContentByNumbers – Must be Logged in
<printerCommand>
<queryContentByNumbers operator="1" dataType="0" day="6" month="4" year="2023" fromNumber="27"
toNumber="27" />
</printerCommand>
11.21 Printer Basic Status Query
<printerCommand>
<queryPrinterStatus operator="1" statusType="0" />
</printerCommand>
11.22 Printer RT Status Query
<printerCommand>
<queryPrinterStatus operator="1" statusType="1" />
</printerCommand>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 94 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
11.23 Display Text Message
<printerCommand>
<displayText operator="1" data="00 ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789A" />
</printerCommand>
11.24 Non-fiscal ePOS-print (for TM printers only)
<epos-print>
<text dw="0" dh="0" description="Coupons" />
<feed type="1" />
<feed type="1" />
<cut type="feed" />
</epos-print>
11.25 setLogo in Management Document
Logo uploaded, programmed in all four positions then set differently for commercial document footer
<printerNonFiscal>
<beginNonFiscal operator="1" />
<printNormal operator="1" font="1" data="LOGO UPLOAD AND PROGRAMMING ..." />
<setLogo operator="1" location="0" index="1" option="0" graphicFormat="B" >123klkjaskdj…………/=</setLogo>
<setLogo location="2" index="2" option="2" comment="Set commercial document footer to existing index 2" />
<printNormal operator="1" font="1" data="LOG UPLOAD AND PROGRAMMING COMPLETE" />
<endNonFiscal operator="1" />
</printerNonFiscal>
11.26 setLogo with printerCommand
<printerCommand>
<setLogo location="3" index="3" comment="operator, option and graphicFormat attributes not necessary" />
</printerCommand>
11.27 RT Query Document Status
<printerCommand>
<directIO command="9205" data="299IEC1234561204202300880033" timeout="6000" />
</printerCommand>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 95 of 96
01/12/2023

Epson Italia Spa Development Guide FP 000 055 EN Rev. U
11.28 RT Commercial Refund Document
If flag SET 14/58 = 0 / NO, replace printRecRefund with printRecItem.
Preferred method with REFUND keyword that includes fiscal serial number:
<printerFiscalReceipt>
<printRecMessage operator="1" message="REFUND 0279 0010 08042023 99IEC123456" messageType="4" />
<beginFiscalReceipt operator="1" />
<printRecRefund operator="1" description="TV" quantity="1" unitPrice="600,00" department="1" justification="1" />
<printRecTotal operator="1" description="Payment refunded" payment="600,00" paymentType="0" index="1"
justification="2" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
The older method with RESO MERCE N. keyword should no longer be used.
11.29 RT Commercial Void Document (Automatic Voiding)
Preferred method with VOID keyword that includes fiscal serial number:
<printerFiscalReceipt>
<printRecMessage operator="1" message="VOID 0279 0010 08042023 99IEC123456" messageType="4" />
</printerFiscalReceipt>
The older method with ANNULLAMENTO N. keyword should no longer be used.
11.30 RT Commercial Void Document (Manual Voiding)
If flag SET 14/59 = 1 / SI, replace printRecItem with printRecRefund.
Preferred method with VOID keyword that includes fiscal serial number:
<printerFiscalReceipt>
<printRecMessage operator="1" message="VOID 0279 0010 08042023 99IEC123456" messageType="4" />
<beginFiscalReceipt operator="1" />
<printRecItem operator="1" description="DVD" quantity="1" unitPrice="12" department="15" justification="1" />
<printRecTotal operator="1" description="Payment cancelled" payment="20" paymentType="0" index="1"
justification="2" />
<endFiscalReceipt operator="1" />
</printerFiscalReceipt>
The older method with ANNULLAMENTO N. keyword should no longer be used.
11.31 Login
<printerCommand>
<directIO command="4038" data="0212345 "
comment="Login password 12345 followed by 95 spaces for a length of 100 (therefore data = 102
characters)" />
</printerCommand>
Epson ePOS fiscal print solution Fiscal printer development guide CONFIDENTIAL Page 96 of 96
01/12/2023