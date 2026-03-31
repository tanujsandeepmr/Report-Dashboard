using System;

namespace ReportsApp.Models
{
    public class ZeroFIRModel
    {
        public int RegisteredIntraState { get; set; }
        public int TransferredIntraState { get; set; }
        public int ConvertedintoFIRsIntraState { get; set; }

        public int RegisteredInterState { get; set; }
        public int TransferredInterState { get; set; }
        public int ConvertedintoFIRsInterState { get; set; }
    }
}

