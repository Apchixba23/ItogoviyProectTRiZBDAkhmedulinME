using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace BookWorldTerminal
{
    public partial class CartWindow : Window
    {
        public CartWindow()
        {
            InitializeComponent();
            RefreshCart();
        }

        private void RefreshCart()
        {
            CartList.ItemsSource = null;
            CartList.ItemsSource = AppSession.Cart;
            decimal sum = AppSession.Cart.Sum(x => x.TotalPrice);
            decimal disc = AppSession.Cart.Sum(x => x.TotalDiscount);
            TotalText.Text = $"Итого к оплате: {sum:N2} ₽";
            DiscountText.Text = $"Ваша скидка: {disc:N2} ₽";
        }

        private void Plus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is CartItem item)
            {
                item.Quantity++;
                RefreshCart();
            }
        }

        private void Minus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is CartItem item)
            {
                item.Quantity--;
                if (item.Quantity <= 0) AppSession.Cart.Remove(item);
                RefreshCart();
            }
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is CartItem item)
            {
                AppSession.Cart.Remove(item);
                RefreshCart();
            }
        }

        private void Checkout_Click(object sender, RoutedEventArgs e)
        {
            if (AppSession.Cart.Count == 0)
            {
                MessageBox.Show("Корзина пуста!");
                return;
            }

            try
            {
                decimal sum = AppSession.Cart.Sum(x => x.TotalPrice);
                decimal disc = AppSession.Cart.Sum(x => x.TotalDiscount);
                var itemsCopy = AppSession.Cart.ToList();

                var res = DbHelper.CreateOrder(AppSession.CurrentUser?.UserID, itemsCopy);

                var sb = new StringBuilder();
                sb.AppendLine("==========================================");
                sb.AppendLine("         ТАЛОН НА ПОЛУЧЕНИЕ ЗАКАЗА        ");
                sb.AppendLine("            ООО «Книжный мир»             ");
                sb.AppendLine("==========================================");
                sb.AppendLine($"Номер заказа:      № {res.OrderID}");
                sb.AppendLine($"Дата заказа:       {res.OrderDate:dd.MM.yyyy}");
                sb.AppendLine($"Дата доставки:     {res.DeliveryDate:dd.MM.yyyy}");
                sb.AppendLine($"Клиент:            {AppSession.CurrentUser?.FullName ?? "Гость"}");
                sb.AppendLine("------------------------------------------");
                sb.AppendLine("Состав заказа:");
                foreach (var it in itemsCopy)
                    sb.AppendLine($" - {it.Product.ProductName} ({it.Quantity} шт.) — {it.TotalPrice:N2} ₽");
                sb.AppendLine("------------------------------------------");
                sb.AppendLine($"Сумма заказа:      {sum:N2} ₽");
                sb.AppendLine($"Сумма скидки:      {disc:N2} ₽");
                sb.AppendLine("==========================================");
                sb.AppendLine($"КОД ПОЛУЧЕНИЯ:     {res.PickupCode}");
                sb.AppendLine("==========================================");

                var dlg = new SaveFileDialog
                {
                    Filter = "Текстовый файл (*.txt)|*.txt",
                    FileName = $"Талон_заказа_{res.OrderID}.txt"
                };

                if (dlg.ShowDialog() == true)
                {
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                }

                MessageBox.Show($"Заказ №{res.OrderID} успешно оформлен!\nКод получения: {res.PickupCode}", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                AppSession.Cart.Clear();
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при оформлении: " + ex.Message);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
