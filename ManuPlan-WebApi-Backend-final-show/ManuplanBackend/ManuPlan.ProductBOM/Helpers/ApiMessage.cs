using System.CodeDom;

namespace ManuPlan.ProductBOM.Helpers
{
    public class ApiMessage
    {
        public const string fetchedSuccessfully = "BOMs fetched successfully!";
        public const string updatedSuccessfully = "BOM updated successfully!";
        public const string addedSuccessfully = "BOM added successfully!";
        public const string deletedSuccessfully = "BOM deleted successfully!";
        public const string statusUpdatedSuccessfully = "BOM status updated successfully!";
        public const string qualityMustBeGreaterThanZero = "Quality must be greater than zero.";
        public const string BomExplodedSuccessfully = "BOM exploded successfully!";


        // Product related messages
        public const string ProductFetchedSuccessfully = "Product fetched successfully!";
        public const string RawMaterialsFetchedSuccessfully = "Raw materials fetched successfully!";
        public const string ProductAddedSuccessfully = "Product added successfully!";
        public const string ProductUpdatedSuccessfully = "Product updated successfully!";
        public const string ProductDeletedSuccessfully = "Product deleted successfully!";
        public const string ProductStatusUpdatedSuccessfully = "Product status updated successfully!";


        //Routing related messages
        public const string RoutingFetchedSuccessfully = "Routing fetched successfully!";
        public const string RoutingAddedSuccessfully = "Routing added successfully!";
        public const string RoutingUpdatedSuccessfully = "Routing updated successfully!";
        public const string RoutingDeletedSuccessfully = "Routing deleted successfully!";
        public const string RoutingStatusUpdatedSuccessfully = "Routing status updated successfully!";



        public const string url = "http://localhost:5001/IAM/auditlogs/post";
        public const string userIdClaim = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier";
    }
}
