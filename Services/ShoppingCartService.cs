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
            if (string.IsNullOrEmpty(cartJson))
            {
                return new List<ShoppingCart>();
            }
            return JsonSerializer.Deserialize<List<ShoppingCart>>(cartJson) ?? new List<ShoppingCart>();
        }

        public void SaveCart(List<ShoppingCart> cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);
            Session.SetString(CartKey, cartJson);
        }

        public void AddToCart(ShoppingCart item)
        {
            var cart = GetCart();
            var existingItem = cart.FirstOrDefault(c => c.ProductId == item.ProductId);
            if (existingItem != null)
            {
                existingItem.Quantity += item.Quantity;
            }
            else
            {
                cart.Add(item);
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
