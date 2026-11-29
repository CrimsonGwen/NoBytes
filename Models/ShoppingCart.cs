namespace Restaurant.Models
{
    public class ShoppingCart
    {
        public int ProductId { get; set; }

        public string Name { get; set; } = string.Empty;

        //public decimal Price { get; set; }

        public int Quantity { get; set; }

        //public decimal Subtotal => Price * Quantity;
    }
}
