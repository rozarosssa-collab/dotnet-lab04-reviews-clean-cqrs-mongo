using AutoMapper;
using Orders.Bll.Dto;
using Orders.Dal.Abstractions;
using Orders.Domain.Exceptions;

namespace Orders.Bll.Services;

public sealed class PaymentService : IPaymentService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public PaymentService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<PaymentDto> GetByOrderIdAsync(int orderId, CancellationToken ct = default)
    {
        var payment = await _uow.Payments.GetByOrderIdAsync(orderId, ct)
                      ?? throw new NotFoundException($"Payment for order {orderId} not found");
        return _mapper.Map<PaymentDto>(payment);
    }
}
