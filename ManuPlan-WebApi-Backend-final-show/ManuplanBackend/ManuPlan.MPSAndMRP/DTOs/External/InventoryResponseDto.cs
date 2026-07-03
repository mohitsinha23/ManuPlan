namespace ManuPlan.MPSAndMRP.DTOs.External
{
    public class InventoryServiceResponse
    {
        public bool Success { get; set; }
        public List<InventoryItemDto> Data { get; set; }
    }

    public class InventoryItemDto
    {
        public Guid ProductID { get; set; }
        public int LocationID { get; set; }
        public decimal QuantityOnHand { get; set; }
        public decimal QuantityReserved { get; set; }

        public decimal AvailableQty =>
            QuantityOnHand - QuantityReserved;
    }
}
