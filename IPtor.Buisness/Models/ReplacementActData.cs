using IPtor.Domain.Entities;
using System;
using System.Collections.Generic;

namespace IPtor.Buisness.Models
{
    public class ReplacementActData
    {
        public Car Car { get; set; }
        public DateTime ActDate { get; set; }
        public Person ResponsiblePerson { get; set; }
        public bool IsBattery { get; set; }
        public string DirectionOfConsumption { get; set; } 

        // Коллекции для таблицы новых и старых деталей
        public List<NewItemData> NewItems { get; set; } = new List<NewItemData>();
        public List<OldItemData> OldItems { get; set; } = new List<OldItemData>();
    }

    public class NewItemData
    {
        public string Name { get; set; }
        public string InventoryNumber { get; set; }
        public int Count { get; set; }
        public decimal Price { get; set; }
    }

    public class OldItemData
    {
        public string Name { get; set; }
        public int Count { get; set; }
    }
}