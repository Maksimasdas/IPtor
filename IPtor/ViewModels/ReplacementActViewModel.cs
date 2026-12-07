using IPtor.Buisness.Interfaces;
using IPtor.Buisness.Models;
using IPtor.Commands;
using IPtor.Domain.Entities;
using IPtor.Helpers;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace IPtor.ViewModels
{
    // Класс для редактирования новой детали в окне
    public class NewItemEditModel : ViewModelBase
    {
        private string _name;
        public string Name { get => _name; set => Set(ref _name, value); }

        private string _inventoryNumber;
        public string InventoryNumber { get => _inventoryNumber; set => Set(ref _inventoryNumber, value); }

        // Поля для АКБ
        private string _startingCurrent;
        public string StartingCurrent { get => _startingCurrent; set => Set(ref _startingCurrent, value); }

        private string _polarity;
        public string Polarity { get => _polarity; set => Set(ref _polarity, value); }

        private string _bodyType;
        public string BodyType { get => _bodyType; set => Set(ref _bodyType, value); }

        // Поля для шин
        private string _width;
        public string Width { get => _width; set => Set(ref _width, value); }

        private string _profile;
        public string Profile { get => _profile; set => Set(ref _profile, value); }

        private string _diameter;
        public string Diameter { get => _diameter; set => Set(ref _diameter, value); }

        private string _model;
        public string Model { get => _model; set => Set(ref _model, value); }
        private decimal _price;
        public decimal Price { get => _price; set => Set(ref _price, value); }

        public NewItemEditModel(string defaultName) { Name = defaultName; }
    }

    public class ReplacementActViewModel : ViewModelBase
    {
        private readonly IReportService _reportService;
        private readonly IPersonService _personService;
        private readonly Car _car;
        private readonly List<object> _oldItems;
        private bool _isBattery;
        public bool IsBattery
        {
            get => _isBattery;
            set => Set(ref _isBattery, value);
        }
        public Action CloseAction { get; set; }
        public bool IsGenerated { get; private set; } = false;
        public List<NewItemEditModel> GeneratedItems { get; private set; }

        public DateTime ActDate { get; set; } = DateTime.Now;

        private ObservableCollection<Person> _persons;
        public ObservableCollection<Person> Persons
        {
            get => _persons;
            set => Set(ref _persons, value);
        }

        public Person SelectedPerson { get; set; }

        // Коллекция новых деталей для редактирования
        public ObservableCollection<NewItemEditModel> NewItems { get; set; }
        public ICommand GenerateCommand { get; }
        public ICommand CloseCommand { get; }

        public ReplacementActViewModel(IReportService reportService, IPersonService personService, Car car, List<object> oldItems, bool isBattery)
        {
            _reportService = reportService;
            _personService = personService;
            _car = car;
            _oldItems = oldItems;
            IsBattery = isBattery;

            NewItems = new ObservableCollection<NewItemEditModel>();
            // Создаем столько строк для новых деталей, сколько выделили старых
            for (int i = 0; i < oldItems.Count; i++)
            {
                NewItems.Add(new NewItemEditModel(""));
            }

            GenerateCommand = new RelayCommand(_ => GenerateAct());
            CloseCommand = new RelayCommand(_ => CloseAction?.Invoke());

            _ = LoadPersonsAsync();
        }

        private async Task LoadPersonsAsync()
        {
            var persons = await _personService.GetAllPersonsAsync();
            Persons = new ObservableCollection<Person>(persons);
        }

        private void GenerateAct()
        {
            if (SelectedPerson == null)
            {
                MessageBox.Show("Выберите ответственного лица!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (NewItems.Any(x => string.IsNullOrWhiteSpace(x.Name) || string.IsNullOrWhiteSpace(x.InventoryNumber)))
            {
                MessageBox.Show("Заполните наименования и инвентарные номера для всех новых деталей!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var data = new ReplacementActData
            {
                Car = _car,
                ActDate = ActDate,
                ResponsiblePerson = SelectedPerson,
                IsBattery = _isBattery
            };

            // Заполняем новые детали
            foreach (var item in NewItems)
            {
                data.NewItems.Add(new NewItemData
                {
                    Name = item.Name,
                    InventoryNumber = item.InventoryNumber,
                    Count = 1,
                    Price = item.Price // <-- Добавили
                });
            }

            // Заполняем старые детали
            foreach (var item in _oldItems)
            {
                if (item is Battery b)
                    data.OldItems.Add(new OldItemData { Name = b.Specifications, Count = 1 });
                else if (item is Tire t)
                    data.OldItems.Add(new OldItemData { Name = $"{t.Brand} {t.Model}", Count = 1 });
            }

            var saveDialog = new SaveFileDialog
            {
                Filter = "Excel files (*.xlsx)|*.xlsx",
                DefaultExt = "xlsx",
                FileName = $"Акт_замены_{(_isBattery ? "АКБ" : "шин")}_{_car.Number.Replace("/", "_")}_{DateTime.Now:yyyyMMdd_HHmm}"
            };

            if (saveDialog.ShowDialog() == true)
            {
                var templatePath = Path.Combine(AppContext.BaseDirectory, "Templates", "Акт_замены_шаблон.xlsx");
                _reportService.GenerateReplacementAct(data, templatePath, saveDialog.FileName);
                FileHelper.OpenFile(saveDialog.FileName);

                IsGenerated = true;
                GeneratedItems = NewItems.ToList();
                CloseAction?.Invoke();
            }
        }
    }
}