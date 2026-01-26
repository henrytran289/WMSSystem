using Indotalent.Infrastructures.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Text;
using System.Xml.Linq;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Indotalent.Pages.PurchaseOrders
{
    [Authorize]
    public class PurchaseOrderListRealModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public PurchaseOrderListRealModel(IHttpClientFactory httpClientFactory, IWebHostEnvironment webHostEnvironment)
        {
            _httpClientFactory = httpClientFactory;
            _webHostEnvironment = webHostEnvironment;
        }

        [TempData]
        public string StatusMessage { get; set; } = string.Empty;

        public List<PurchaseOrderDto> PurchaseOrders { get; set; } = new();

        public async Task OnGetAsync()
        {
            this.SetupViewDataTitleFromUrl();
            this.SetupStatusMessage();
            StatusMessage = this.ReadStatusMessage();

            await LoadPurchaseOrders();
        }

        private async Task LoadPurchaseOrders()
        {
            var client = _httpClientFactory.CreateClient();
            var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes("tkv01:Taka@2024"));
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);

            var soapEnvelope = @"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"" 
               xmlns:tns=""urn:microsoft-dynamics-schemas/page/purchaseorderapi"">
    <soap:Body>
        <tns:ReadMultiple>
            <tns:filter>
                <tns:Field>No</tns:Field>
                <tns:Criteria></tns:Criteria>
            </tns:filter>
            <tns:setSize>100</tns:setSize>
        </tns:ReadMultiple>
    </soap:Body>
</soap:Envelope>";

            var content = new StringContent(soapEnvelope, Encoding.UTF8, "text/xml");
            content.Headers.Add("SOAPAction", "urn:microsoft-dynamics-schemas/page/purchaseorderapi:ReadMultiple");

            try
            {
                var response = await client.PostAsync(
                    "http://192.168.80.59:7247/TKV/WS/TKV/Page/PurchaseOrderAPI",
                    content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    PurchaseOrders = ParsePurchaseOrders(responseContent);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading purchase orders: {ex.Message}";
            }
        }

        private List<PurchaseOrderDto> ParsePurchaseOrders(string xmlContent)
        {
            var orders = new List<PurchaseOrderDto>();

            XDocument doc = XDocument.Parse(xmlContent);
            XNamespace ns = "urn:microsoft-dynamics-schemas/page/purchaseorderapi";

            var purchaseOrders = doc.Descendants(ns + "PurchaseOrderAPI");

            foreach (var po in purchaseOrders)
            {
                var order = new PurchaseOrderDto
                {
                    No = po.Element(ns + "No")?.Value ?? "",
                    BuyFromVendorNo = po.Element(ns + "Buy_from_Vendor_No")?.Value ?? "",
                    BuyFromVendorName = po.Element(ns + "Buy_from_Vendor_Name")?.Value ?? "",
                    LocationCode = po.Element(ns + "Location_Code")?.Value ?? "",
                    DocumentDate = po.Element(ns + "Document_Date")?.Value ?? "",
                    Status = po.Element(ns + "Status")?.Value ?? "",
                    Amount = CalculateAmount(po, ns)
                };

                orders.Add(order);
            }

            return orders;
        }

        private decimal CalculateAmount(XElement po, XNamespace ns)
        {
            decimal total = 0;
            var lines = po.Descendants(ns + "Purchase_Order_Line");

            foreach (var line in lines)
            {
                var lineAmount = line.Element(ns + "Line_Amount")?.Value;
                if (decimal.TryParse(lineAmount, out decimal amount))
                {
                    total += amount;
                }
            }

            return total;
        }
    }

    public class PurchaseOrderDto
    {
        public string No { get; set; }
        public string BuyFromVendorNo { get; set; }
        public string BuyFromVendorName { get; set; }
        public string LocationCode { get; set; }
        public string DocumentDate { get; set; }
        public string Status { get; set; }
        public decimal Amount { get; set; }
    }
}