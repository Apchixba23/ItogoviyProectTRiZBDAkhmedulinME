using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace BookWorldTerminal
{
    public partial class OrdersWindow : Window
    {
        public OrdersWindow()
        {
            InitializeComponent();
            StatusBox.ItemsSource = DbHelper.GetStatuses();
            LoadOrders();
        }

        private void LoadOrders()
        {
            OrdersGrid.ItemsSource = DbHelper.GetOrders();
        }

        private void OrdersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is OrderView ord)
            {
                StatusBox.SelectedValue = ord.StatusID;
                DeliveryPicker.SelectedDate = ord.DeliveryDate;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is not OrderView ord)
            {
                MessageBox.Show("Выберите заказ в таблице сверху!");
                return;
            }

            if (StatusBox.SelectedValue is int statusId)
            {
                try
                {
                    DbHelper.UpdateOrder(ord.OrderID, statusId, DeliveryPicker.SelectedDate);
                    MessageBox.Show($"Заказ №{ord.OrderID} обновлён!", "Сохранено", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadOrders();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка обновления: " + ex.Message);
                }
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
