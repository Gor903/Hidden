using System;

namespace Hidden.Core
{
    // One payment at the store; the token tells it from every other purchase of the same product.
    public readonly struct Purchase
    {
        public readonly string ProductId;
        public readonly string Token;

        public Purchase(string productId, string token)
        {
            if (string.IsNullOrEmpty(productId)) throw new ArgumentException("A purchase needs a product.", nameof(productId));
            if (string.IsNullOrEmpty(token)) throw new ArgumentException("A purchase needs a token.", nameof(token));
            ProductId = productId;
            Token = token;
        }
    }
}
