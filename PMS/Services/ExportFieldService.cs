using PMS.Models;

namespace PMS.Services;

public class ExportFieldService
{
    public List<ExportField> GetFields()
    {
        return new List<ExportField>
        {
            new ExportField
            {
                Key = "ItemName",
                DisplayName = "Item Name",
                SourceTable = "Items",
                SourceColumn = "ItemName",
                Group = "Item Information"
            },
            new ExportField
            {
                Key = "ItemID",
                DisplayName = "Item ID",
                SourceTable = "Items",
                SourceColumn = "ItemID",
                Group = "Item Information"
            },
            new ExportField
            {
                Key = "Category",
                DisplayName = "Category",
                SourceTable = "Items",
                SourceColumn = "Category",
                Group = "Item Information"
            }
        };
    }
}