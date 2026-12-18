using System.Collections.Generic;
using System.Linq;

namespace BookWorldTerminal
{
    public static class AppSession
    {
        public static User? CurrentUser { get; set; }
        public static List<CartItem> Cart { get; } = new();

        public static void AddToCart(Product p)
        {
            var existing = Cart.FirstOrDefault(x => x.Product.Article == p.Article);
            if (existing != null) existing.Quantity++;
            else Cart.Add(new CartItem { Product = p, Quantity = 1 });
        }
    }
}
