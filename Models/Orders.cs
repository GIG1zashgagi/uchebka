using System;

namespace VeloDrive.Models
{
    public class Order
    {
        public int OrderId { get; set; }
        public string OrderArticle { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime DeliveryDate { get; set; }
        public int PickupPointId { get; set; }
        public string Address { get; set; }
        public int UserId { get; set; }
        public string ClientName { get; set; }
        public int ReceiveCode { get; set; }
        public int StatusId { get; set; }
        public string StatusName { get; set; }

        public string OrderDateText
        {
            get { return OrderDate.ToString("dd.MM.yyyy"); }
        }

        public string DeliveryDateText
        {
            get { return DeliveryDate.ToString("dd.MM.yyyy"); }
        }
    }

    public class OrderLine
    {
        public string Article { get; set; }
        public int Quantity { get; set; }
    }

    public class LookupItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
}
