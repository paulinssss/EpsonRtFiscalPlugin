using System;

namespace Resto.Front.Api.EpsonRtFiscalPlugin.Protocol
{
    internal sealed class EpsonProtocolException : Exception
    {
        public string ErrorCode { get; }

        public string PrinterStatus { get; }

        public string RawResponseXml { get; }

        public EpsonProtocolException(
            string errorCode,
            string message,
            string printerStatus = null,
            string rawResponseXml = null,
            Exception innerException = null)
            : base(message, innerException)
        {
            ErrorCode = errorCode ?? string.Empty;
            PrinterStatus = printerStatus ?? string.Empty;
            RawResponseXml = rawResponseXml ?? string.Empty;
        }
    }
}
