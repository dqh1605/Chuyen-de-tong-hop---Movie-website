using Microsoft.AspNetCore.Mvc;

namespace MovieTicket.Models.VNPay
{
    public class PaymentInformationModel
    {
        public string OrderType { get; set; }
        public double Amount { get; set; }
        public string OrderDescription { get; set; }
        public string Name { get; set; }

        // Do server gán, không nhận giá trị từ form
        [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
        public string? TxnRef { get; set; }

    }
}
