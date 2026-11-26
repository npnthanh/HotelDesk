using HotelDesk.Domain.Common;

namespace HotelDesk.Domain.Entities;

/// <summary>Dịch vụ phát sinh trong thời gian lưu trú: minibar, giặt là, ăn sáng...</summary>
public class ServiceItem : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
}
