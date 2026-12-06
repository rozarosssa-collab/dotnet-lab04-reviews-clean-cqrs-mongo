using AutoMapper;
using Orders.Bll.Dto;
using Orders.Domain.Models;

namespace Orders.Bll.Mapping;

/// <summary>Усі мапінги сервісу замовлень зібрано тут; конфігурацію перевіряє юніт-тест.</summary>
public class OrderProfile : Profile
{
    public OrderProfile()
    {
        CreateMap<OrderItem, OrderItemDto>();
        CreateMap<Order, OrderDto>();                 // Status (enum) -> string автоматично
        CreateMap<OrderPayment, PaymentDto>();

        CreateMap<Product, ProductDto>();
        CreateMap<CreateProductDto, Product>()
            .ForMember(p => p.UpdatedAt, o => o.Ignore());
        CreateMap<UpdateProductDto, Product>()
            .ForMember(p => p.Id, o => o.Ignore())
            .ForMember(p => p.UpdatedAt, o => o.Ignore());
    }
}
