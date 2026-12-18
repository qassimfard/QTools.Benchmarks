public class Invoice
{
    public int Id { get; set; }
    public int Branch { get; set; }
    public string Customer { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public decimal Tax { get; set; }
    public bool Posted { get; set; }
    public int Item { get; set; }
    public string Note { get; set; }
    public int Store { get; set; }
    public int Quantity { get; set; }
    public int Currency { get; set; }
    public int Unit { get; set; }
    public int Cost { get; set; }
    public int Discount { get; set; }
    public int UserId { get; set; }
    public int CostCenter { get; set; }
    public int Account { get; set; }
    public int Region { get; set; }
    public int Category { get; set; }
    public int Serial { get; set; }
    public int ProjectId { get; set; }
    public int Salesman { get; set; }
    public int Payment { get; set; }
    public int TaxCode { get; set; }
    public int Status { get; set; }
    public bool IsCredit { get; set; }
    public bool IsReturn { get; set; }
    public bool IsPaid { get; set; }
    public string Reference { get; set; }
}
