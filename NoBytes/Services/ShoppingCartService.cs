using System.Text.Json;
using Restaurant.Models;
namespace Restaurant.Services
{
    public class ShoppingCartService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private const string CartKey = "ShoppingCart";

        public ShoppingCartService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ISession Session => _httpContextAccessor.HttpContext.Session;

        public List<ShoppingCart> GetCart()
        {
            var cartJson = Session.GetString(CartKey);
            return string.IsNullOrEmpty(cartJson)
                ? new List<ShoppingCart>() 
                : JsonSerializer.Deserialize<List<ShoppingCart>>(cartJson) 
                ?? new List<ShoppingCart>();
            
        }

        public void SaveCart(List<ShoppingCart> cart)
        {
            Session.SetString(CartKey, JsonSerializer.Serialize(cart));
        }

        public void AddToCart(ShoppingCart items)
        {
            var cart = GetCart();

            var existingItem = cart.FirstOrDefault(c => c.ProductId == items.ProductId);
           
                if (existingItem != null)
                {
                    existingItem.Quantity ++;
                }
                else
                {
                    cart.Add(items);
                }
            
            SaveCart(cart);
        }

        public void IncreaseQuantity(int productId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);
            if (item != null)
            {
                item.Quantity++;
                SaveCart(cart);
            }
        }

        public void DecreaseQuantity(int productId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);
            if (item != null)
            {
                if (item.Quantity > 1)
                {
                    item.Quantity--;
                }
                else
                {
                    cart.Remove(item);
                }
                SaveCart(cart);
            }
        }
        public void RemoveFromCart(int productId)
        {
            var cart = GetCart();
            cart.RemoveAll(c => c.ProductId == productId);
            SaveCart(cart);
        }
        public int GetCartCount()
        {
            return GetCart().Sum(x => x.Quantity);
        }
        public int GetTotalQuantity()
        {
            var cart = GetCart();
            return cart.Sum(c => c.Quantity);
        }
        public void ClearCart()
        {
            Session.Remove(CartKey);
        }
    }
}
