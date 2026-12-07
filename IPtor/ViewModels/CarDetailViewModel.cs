using IPtor.Buisness.Interfaces;
using IPtor.Buisness.Models;
using IPtor.Buisness.Services;
using IPtor.Commands;
using IPtor.Domain.Entities;
using IPtor.Domain.Enums;
using IPtor.Helpers;
using IPtor.Views;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace IPtor.ViewModels
{
    public class CarDetailViewModel : ViewModelBase
    {
        private readonly ICarService _carService;
        private readonly IPersonService _personService;
        private readonly IReportService _reportService;
        private readonly int _carId;
        private List<int> _deletedBatteryIds = new List<int>();
        private List<int> _deletedTireIds = new List<int>();

        public Action CloseAction { get; set; } //для закрытия окна после добавлнеия машины

        private Car _car;
        public Car Car
        {
            get => _car;
            set => Set(ref _car, value);
        }

        public ObservableCollection<Battery> Batteries { get; set; }
        public ObservableCollection<Tire> Tires { get; set; }
        public ObservableCollection<Defects> Defects { get; set; }
        public ObservableCollection<DefectsTO> DefectsTO { get; set; }
        public ObservableCollection<string> ServiceTypes { get; } //добавлено потому что было сразу пропущено

        //команда сохранения изменений
        public ICommand SaveCommand { get; }

        // Команды для батарей
        public ICommand AddBatteryCommand { get; }
        public ICommand DeleteBatteryCommand { get; }

        // Команды для шин
        public ICommand AddTireCommand { get; }
        public ICommand DeleteTireCommand { get; }

        //кодманда для обновления списка истории актов
        public ICommand RefreshCommand { get; }

        //команды для актов
        public ICommand OpenDefectActCommand { get; }
        public ICommand OpenTOActCommand { get; }

        //для работы эскей
        public ICommand CloseCommand { get; }

        // Выбранные элементы
        private Battery _selectedBattery;
        public Battery SelectedBattery
        {
            get => _selectedBattery;
            set => Set(ref _selectedBattery, value);
        }

        private Tire _selectedTire;
        public Tire SelectedTire
        {
            get => _selectedTire;
            set => Set(ref _selectedTire, value);
        }

        //выбранные акты
        private Defects _selectedDefect;
        public Defects SelectedDefect
        {
            get => _selectedDefect;
            set => Set(ref _selectedDefect, value);
        }
        private DefectsTO _selectedDefectTO;
        public DefectsTO SelectedDefectTO
        {
            get => _selectedDefectTO;
            set => Set(ref _selectedDefectTO, value);
        }

        public CarDetailViewModel(ICarService carService, IPersonService personService, IReportService reportService, int carId)
        {
            _carService = carService;
            _personService = personService;
            _reportService = reportService;
            _carId = carId;

            //помоему не хватает заполнения комбобокса служб
            ServiceTypes = new ObservableCollection<string>();
            foreach (var service in System.Enum.GetValues(typeof(ServiceType)).Cast<ServiceType>())
            {
                ServiceTypes.Add(service.ToString());
            }

            Batteries = new ObservableCollection<Battery>();
            Tires = new ObservableCollection<Tire>();
            Defects = new ObservableCollection<Defects>();
            DefectsTO = new ObservableCollection<DefectsTO>();

            SaveCommand = new RelayCommand(async _ => await SaveAsync());

            AddBatteryCommand = new RelayCommand(_ => AddBattery());
            DeleteBatteryCommand = new RelayCommand(_ => DeleteBattery(), _ => SelectedBattery != null);

            AddTireCommand = new RelayCommand(_ => AddTire());
            DeleteTireCommand = new RelayCommand(_ => DeleteTire(), _ => SelectedTire != null);
            RefreshCommand = new RelayCommand(async _ => await LoadCarAsync());

            OpenDefectActCommand = new RelayCommand(_ => OpenDefectAct(), _ => SelectedDefect != null);
            OpenTOActCommand = new RelayCommand(_ => OpenTOAct(), _ => SelectedDefectTO != null);

            CloseCommand = new RelayCommand(_ => CloseAction?.Invoke());

            _ = LoadCarAsync();
        }

        private async Task LoadCarAsync()
        {
            var car = await _carService.GetCarWithFullInfoAsync(_carId);
            if (car == null) return;

            Car = car;

            Batteries.Clear();
            Tires.Clear();
            Defects.Clear();
            DefectsTO.Clear();

            foreach (var b in car.Batteries) Batteries.Add(b);
            foreach (var t in car.Tires) Tires.Add(t);
            foreach (var d in car.Defects) Defects.Add(d);
            foreach (var dt in car.DefectsTO) DefectsTO.Add(dt);
        }

        private async Task SaveAsync()
        {
            if (Car == null) return;

            try
            {
                // 1. Сохраняем машину и применяем удаления (в одном запросе)
                await _carService.SaveCarDetailsAsync(Car, _deletedBatteryIds, _deletedTireIds);

                // 2. Добавляем/обновляем оставшиеся батареи
                foreach (var battery in Batteries)
                {
                    if (battery.BatteryId == 0)
                        await _carService.AddBatteryAsync(battery);
                    else
                        await _carService.UpdateBatteryAsync(battery);
                }

                // 3. Добавляем/обновляем оставшиеся шины
                foreach (var tire in Tires)
                {
                    if (tire.TireId == 0)
                        await _carService.AddTireAsync(tire);
                    else
                        await _carService.UpdateTireAsync(tire);
                }

                MessageBox.Show("Изменения сохранены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                CloseAction?.Invoke();
            }
            catch (Exception ex)
            {
                // Достаем самую глубокую ошибку (внутреннюю)
                var innerEx = ex;
                while (innerEx.InnerException != null) innerEx = innerEx.InnerException;

                MessageBox.Show($"Ошибка сохранения: {innerEx.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddBattery()
        {
            var battery = new Battery
            {
                CarId = _carId,
                Specifications = "Новая",
                StartingCurrent = "",
                Polarity = "",
                BodyType = "",
                InstallationDate = System.DateTime.Now
            };
            Batteries.Add(battery);
        }

        private void DeleteBattery()
        {
            if (SelectedBattery == null) return;

            // Если это не новая батарея (у неё есть ID), запоминаем её
            if (SelectedBattery.BatteryId != 0)
                _deletedBatteryIds.Add(SelectedBattery.BatteryId);

            Batteries.Remove(SelectedBattery);
        }

        private void AddTire()
        {
            var tire = new Tire
            {
                CarId = _carId,
                Width = 0,
                Profile = null,
                Diameter = 0,
                Brand = "Новая",
                Model = "",
                InstallationDate = System.DateTime.Now
            };
            Tires.Add(tire);
        }

        private void DeleteTire()
        {
            if (SelectedTire == null) return;

            if (SelectedTire.TireId != 0)
                _deletedTireIds.Add(SelectedTire.TireId);

            Tires.Remove(SelectedTire);
        }

        //методы для восстановления акта из истории
        private async Task OpenDefectAct()
        {
            if (SelectedDefect == null || Car == null) return;

            //создаем вьюмодел для окна акта
            var actVM = new TransferActViewModel(_carService, _personService, _reportService, Car);

            //передаем ей существующий акт
            actVM.SetExistingDefect(SelectedDefect);

            //загружаем список сотрудников
            await actVM.LoadPersonsAsync();

            //применяем данные из сущ. акта
            actVM.ApplyExistingDefect();

            // Включаем режим редактирования (чтобы не создавать дубль в БД)
            actVM.IsEditMode = true;

            // 6. Открываем окно
            var window = new TransferActView(actVM);
            window.ShowDialog();
        }

        private async Task OpenTOAct()
        {
            if (SelectedDefectTO == null || Car == null) return;

            var ActVM = new TOActViewModel(_personService, _reportService, _carService, Car);
            ActVM.SetExistingDefect(SelectedDefectTO);

            await ActVM.LoadPersonsAsync();
            ActVM.ApplyExistingDefect();

            ActVM.IsEditMode = true;

            var window = new TOActView(ActVM);
            window.ShowDialog();
        }

        public void CreateBatteryReplacementAct(List<Battery> selectedBatteries)
        {
            if (selectedBatteries == null || !selectedBatteries.Any()) return;

            var oldItems = selectedBatteries.Cast<object>().ToList();

            var vm = new ReplacementActViewModel(_reportService, _personService, Car, oldItems, isBattery: true);
            var window = new ReplacementActView(vm);
            window.ShowDialog();
            if (vm.IsGenerated)
            {
                foreach (var b in selectedBatteries)
                {
                    _deletedBatteryIds.Add(b.BatteryId);
                    Batteries.Remove(b);
                }

                foreach (var newItem in vm.GeneratedItems)
                {
                    var battery = new Battery
                    {
                        CarId = _carId,
                        Specifications = newItem.Name,
                        StartingCurrent = newItem.StartingCurrent,
                        Polarity = newItem.Polarity,
                        BodyType = newItem.BodyType,
                        InstallationDate = DateTime.Now
                    };
                    Batteries.Add(battery);
                }
            }
        }

        public void CreateTireReplacementAct(List<Tire> selectedTires)
        {
            if (selectedTires == null || !selectedTires.Any()) return;

            var oldItems = selectedTires.Cast<object>().ToList();

            var vm = new ReplacementActViewModel(_reportService, _personService, Car, oldItems, isBattery: false);
            var window = new ReplacementActView(vm);
            window.ShowDialog();

            if (vm.IsGenerated)
            {
                foreach (var t in selectedTires)
                {
                    _deletedTireIds.Add(t.TireId);
                    Tires.Remove(t);
                }

                foreach (var newItem in vm.GeneratedItems)
                {
                    var tire = new Tire
                    {
                        CarId = _carId,
                        Brand = newItem.Name,
                        Model = newItem.Model,

                        // Парсим числа, так как в шинах они типа int/float, а в окне мы вводим строки
                        Width = float.TryParse(newItem.Width, out var w) ? w : 0,
                        Profile = float.TryParse(newItem.Profile, out var p) ? p : (float?)null,
                        Diameter = int.TryParse(newItem.Diameter, out var d) ? d : 0,

                        InstallationDate = DateTime.Now
                    };
                    Tires.Add(tire);
                }
            }
        }
    }
}
