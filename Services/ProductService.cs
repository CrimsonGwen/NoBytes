using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Services;
public class ProductService
{
    private readonly RestaurantContext _context;
    private readonly IMapper _mapper;

    public ProductService(RestaurantContext context, IMapper mapper)
    {
        _context = context;
    }

    public async Task<List<OrderViewModel>> GetAllProductsAsync()
    {
        return await _context.Producten.Include(p => p.PrijsProducten)
            .Select(p => new OrderViewModel
            {
                Id = p.Id,
                Naam = p.Naam,
                Beschrijving = p.Beschrijving,
                AllergenenInfo = p.AllergenenInfo,
                //ProductPrijsId = p.ProductPrijsId != null ? p.ProductPrijsId.Value : 0
            })
            .ToListAsync();


    }

    public async Task<OrderViewModel?> GetProductByIdAsync(int id)
    {
        var product = await _context.Producten.FindAsync(id);
        if (product == null)
        {
            return null;
        }
        var productViewModel = new OrderViewModel
        {
            Id = product.Id,
            Naam = product.Naam,
            Beschrijving = product.Beschrijving,
            AllergenenInfo = product.AllergenenInfo,
            //PrijsId = product.PrijsId
        };
        return productViewModel;
    }   

    public async Task<List<ProductPrijzenViewModel>> GetPrijsByProductIdAsync()
    {
       return await _context.PrijsProducten.OrderBy(c => c.Prijs).Select(c => new ProductPrijzenViewModel
       {
           Id = c.Id,
           datumVanaf = c.DatumVanaf ?? DateTime.MinValue,
           prijs = (double)c.Prijs
       }).ToListAsync();

    }
}
