using Indotalent.Infrastructures.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Indotalent.Pages.PurchaseOrders
{
    [Authorize]
    public class PurchaseOrderDetailModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public PurchaseOrderDetailModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [TempData]
        public string StatusMessage { get; set; } = string.Empty;

        public PurchaseOrderDto PurchaseOrder { get; set; } = new PurchaseOrderDto();
        public List<PurchaseOrderLineDto> PurchaseOrderLines { get; set; } = new List<PurchaseOrderLineDto>();

        public async Task OnGetAsync(string no)
        {
            if (string.IsNullOrEmpty(no))
            {
                StatusMessage = "Error: Purchase order number is required.";
                return;
            }

            this.SetupViewDataTitleFromUrl();
            this.SetupStatusMessage();
            StatusMessage = this.ReadStatusMessage();

            await LoadPurchaseOrderDetails(no);
        }

        private async Task LoadPurchaseOrderDetails(string no)
        {
            var client = _httpClientFactory.CreateClient();

            // Set up Basic Authentication
            var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes("tkv01:Taka@2024"));
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);

            var soapEnvelope = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<soap:Envelope xmlns:soap=""http://schemas.xmlsoap.org/soap/envelope/"" 
               xmlns:tns=""urn:microsoft-dynamics-schemas/page/purchaseorderapi"">
    <soap:Body>
        <tns:Read>
            <tns:No>{no}</tns:No>
        </tns:Read>
    </soap:Body>
</soap:Envelope>";

            var content = new StringContent(soapEnvelope, Encoding.UTF8, "text/xml");
            content.Headers.Add("SOAPAction", "urn:microsoft-dynamics-schemas/page/purchaseorderapi:Read");

            try
            {
                var response = await client.PostAsync(
                    "http://192.168.80.59:7247/TKV/WS/TKV/Page/PurchaseOrderAPI",
                    content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    ParsePurchaseOrderDetails(responseContent);
                }
                else
                {
                    StatusMessage = $"Error: {response.StatusCode} - Failed to load purchase order details.";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading purchase order details: {ex.Message}";
            }
        }

        private void ParsePurchaseOrderDetails(string xmlContent)
        {
            XDocument doc = XDocument.Parse(xmlContent);
            XNamespace ns = "urn:microsoft-dynamics-schemas/page/purchaseorderapi";
            XNamespace soap = "http://schemas.xmlsoap.org/soap/envelope/";

            var purchaseOrderElement = doc.Descendants(ns + "PurchaseOrderAPI").FirstOrDefault();

            if (purchaseOrderElement != null)
            {
                PurchaseOrder = new PurchaseOrderDto
                {
                    No = purchaseOrderElement.Element(ns + "No")?.Value ?? "",
                    BuyFromVendorNo = purchaseOrderElement.Element(ns + "Buy_from_Vendor_No")?.Value ?? "",
                    BuyFromVendorName = purchaseOrderElement.Element(ns + "Buy_from_Vendor_Name")?.Value ?? "",
                    LocationCode = purchaseOrderElement.Element(ns + "Location_Code")?.Value ?? "",
                    DocumentDate = purchaseOrderElement.Element(ns + "Document_Date")?.Value ?? "",
                    Status = purchaseOrderElement.Element(ns + "Status")?.Value ?? ""
                    // Add more header fields if needed
                };

                var lines = purchaseOrderElement.Element(ns + "PurchLines")?.Descendants(ns + "Purchase_Order_Line") ?? Enumerable.Empty<XElement>();

                foreach (var line in lines)
                {
                    var orderLine = new PurchaseOrderLineDto
                    {
                        Type = line.Element(ns + "Type")?.Value ?? "",
                        No = line.Element(ns + "No")?.Value ?? "",
                        Description = line.Element(ns + "Description")?.Value ?? "",
                        LocationCode = line.Element(ns + "Location_Code")?.Value ?? "",
                        Quantity = decimal.TryParse(line.Element(ns + "Quantity")?.Value, out decimal qty) ? qty : 0,
                        VATProdPostingGroup = line.Element(ns + "VAT_Prod_Posting_Group")?.Value ?? "",
                        UnitOfMeasureCode = line.Element(ns + "Unit_of_Measure_Code")?.Value ?? ""
                        // Add more line fields if needed, e.g., Line_Amount for totals
                    };

                    PurchaseOrderLines.Add(orderLine);
                }
            }
            else
            {
                StatusMessage = "Error: Unable to parse purchase order details.";
            }
        }
    }


    public class PurchaseOrderLineDto
    {
        public string Type { get; set; }
        public string No { get; set; }
        public string Description { get; set; }
        public string LocationCode { get; set; }
        public decimal Quantity { get; set; }
        public string VATProdPostingGroup { get; set; }
        public string UnitOfMeasureCode { get; set; }
        // Add more line properties as needed, e.g., public decimal LineAmount { get; set; }
    }
}