namespace Core.Dto;

// Другий тип домену «Склад»: сам склад. Використовується в додатковому завданні
// (файл із рядками двох видів: P — товар, W — склад).
public sealed record WarehouseDto(string Id, string Name, string City);
