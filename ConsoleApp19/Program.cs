using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace WarehouseApp
{
    internal class Program
    {
        const int MaxRecords = 100;
        const int MaxCategories = 20;
        const int MaxUsers = 50;
        const string CsvSeparator = ";";

        static string[] partNames = new string[MaxRecords];
        static string[] partCodes = new string[MaxRecords];
        static int[] partCategoryIds = new int[MaxRecords];
        static int[] partQuantities = new int[MaxRecords];
        static decimal[] partPrices = new decimal[MaxRecords];
        static string[] partShelves = new string[MaxRecords];
        static int recordCount = 0;

        static int[] categoryIds = new int[MaxCategories];
        static string[] categoryNames = new string[MaxCategories];
        static int categoryCount = 0;

        static string[] userLogins = new string[MaxUsers];
        static string[] userPasswords = new string[MaxUsers];
        static string[] userFullNames = new string[MaxUsers];
        static string[] userRoles = new string[MaxUsers];
        static int userCount = 0;

        static int currentUserIndex = -1;
        static bool hasUnsavedChanges = false;

        static string DataFolder => AppDomain.CurrentDomain.BaseDirectory;
        static string RecordsFilePath => PathTo("records.txt");
        static string CategoriesFilePath => PathTo("categories.txt");
        static string UsersFilePath => PathTo("users.txt");
        static string CsvFilePath => PathTo("records.csv");

        static string PathTo(string fileName)
        {
            return Path.Combine(DataFolder, fileName);
        }

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            InitDefaultCategories();
            InitDefaultUsers();

            LoadCategoriesFromFile(true);
            LoadUsersFromFile(true);
            LoadRecordsFromFile(true);

            Console.WriteLine("Папка файлів даних: " + DataFolder);

            while (true)
            {
                if (currentUserIndex == -1)
                {
                    if (!RunAuthScreen())
                    {
                        break;
                    }
                }
                else
                {
                    if (!RunMainMenu())
                    {
                        break;
                    }
                }
            }

            Console.WriteLine("Роботу програми завершено.");
        }

        static bool RunAuthScreen()
        {
            Console.WriteLine();
            Console.WriteLine("=== АВТОРИЗАЦІЯ: СКЛАД ЗАПЧАСТИН ===");
            Console.WriteLine("1 - Увійти");
            Console.WriteLine("2 - Зареєструватися");
            Console.WriteLine("0 - Вихід із програми");
            Console.Write("Оберіть дію (0 - 2): ");

            string choice = ReadLineSafe();

            switch (choice)
            {
                case "1":
                    LoginUser();
                    return true;
                case "2":
                    RegisterUser();
                    return true;
                case "0":
                    return ConfirmExitIfUnsaved();
                default:
                    Console.WriteLine("Невірний вибір. Введіть 0, 1 або 2.");
                    return true;
            }
        }

        static void LoginUser()
        {
            Console.WriteLine();
            Console.WriteLine("--- Вхід у систему ---");
            Console.Write("Логін: ");
            string login = ReadLineSafe();
            Console.Write("Пароль: ");
            string password = ReadMaskedPassword();

            int foundIndex = FindUserIndex(login);
            if (foundIndex != -1 && userPasswords[foundIndex] == password)
            {
                currentUserIndex = foundIndex;
                Console.WriteLine("Вітаємо, " + userFullNames[currentUserIndex] + " (" + userRoles[currentUserIndex] + ")!");
            }
            else
            {
                Console.WriteLine("Помилка: невірний логін або пароль.");
            }
        }

        static void RegisterUser()
        {
            Console.WriteLine();
            Console.WriteLine("--- Реєстрація нового користувача ---");

            if (userCount >= MaxUsers)
            {
                Console.WriteLine("Досягнуто максимальну кількість користувачів.");
                return;
            }

            Console.Write("Логін (3 - 20 символів, латиниця/цифри/дефіс): ");
            string login = ReadLineSafe();

            if (!IsValidLatinLogin(login))
            {
                Console.WriteLine("Помилка: логін має містити 3-20 символів (тільки латинські літери, цифри або дефіс).");
                return;
            }

            if (FindUserIndex(login) != -1)
            {
                Console.WriteLine("Помилка: користувач із таким логіном уже існує.");
                return;
            }

            Console.Write("Пароль (мін. 4 символи): ");
            string password = ReadMaskedPassword();
            if (password.Length < 4 || password.Contains("|"))
            {
                Console.WriteLine("Помилка: пароль має бути не коротшим за 4 символи і не містити '|'.");
                return;
            }

            Console.Write("Прізвище та ім'я: ");
            string fullName = ReadLineSafe();
            if (string.IsNullOrWhiteSpace(fullName) || fullName.Contains("|"))
            {
                Console.WriteLine("Помилка: введіть коректне ім'я без символу '|'.");
                return;
            }

            userLogins[userCount] = login;
            userPasswords[userCount] = password;
            userFullNames[userCount] = fullName;
            userRoles[userCount] = "користувач";
            userCount++;

            SaveUsersToFile(true);
            Console.WriteLine("Користувача «" + login + "» створено. Тепер увійдіть у систему.");
        }

        static bool IsValidLatinLogin(string login)
        {
            if (login.Length < 3 || login.Length > 20)
            {
                return false;
            }

            for (int i = 0; i < login.Length; i++)
            {
                char c = login[i];
                bool isLatinUpper = c >= 'A' && c <= 'Z';
                bool isLatinLower = c >= 'a' && c <= 'z';
                bool isDigit = c >= '0' && c <= '9';
                bool isDash = c == '-' || c == '_';

                if (!isLatinUpper && !isLatinLower && !isDigit && !isDash)
                {
                    return false;
                }
            }

            return true;
        }

        static bool RunMainMenu()
        {
            bool isAdmin = userRoles[currentUserIndex] == "адміністратор";

            Console.WriteLine();
            Console.WriteLine("=== СКЛАД ЗАПЧАСТИН (" + userFullNames[currentUserIndex] + " | " + userRoles[currentUserIndex] + ") ===");

            if (isAdmin)
            {
                Console.WriteLine("1  - Показати всі записи");
                Console.WriteLine("2  - Додати запис");
                Console.WriteLine("3  - Пошук запчастин");
                Console.WriteLine("4  - Редагувати запис");
                Console.WriteLine("5  - Видалити запис");
                Console.WriteLine("6  - Зведена таблиця (категорії / полиці)");
                Console.WriteLine("7  - Сортування");
                Console.WriteLine("8  - Зберегти у файл");
                Console.WriteLine("9  - Експорт у CSV та імпорт з CSV");
                Console.WriteLine("10 - Заповнити тестовими даними");
                Console.WriteLine("11 - Довідник категорій");
                Console.WriteLine("12 - Дослід із кодами символів та UTF-8");
                Console.WriteLine("13 - Змінити пароль");
                Console.WriteLine("14 - Вийти з облікового запису");
                Console.WriteLine("0  - Вихід із програми");
                Console.Write("Оберіть пункт меню (0 - 14): ");

                string choice = ReadLineSafe();
                switch (choice)
                {
                    case "1":
                        ShowAllRecords();
                        return true;
                    case "2":
                        AddRecord();
                        return true;
                    case "3":
                        SearchRecords();
                        return true;
                    case "4":
                        EditRecord();
                        return true;
                    case "5":
                        DeleteRecord();
                        return true;
                    case "6":
                        ShowPivotTable();
                        return true;
                    case "7":
                        SortRecordsMenu();
                        return true;
                    case "8":
                        SaveAllData();
                        return true;
                    case "9":
                        CsvMenu();
                        return true;
                    case "10":
                        SeedTestData();
                        return true;
                    case "11":
                        ManageCategoriesMenu();
                        return true;
                    case "12":
                        RunEncodingExperiment();
                        return true;
                    case "13":
                        ChangePassword();
                        return true;
                    case "14":
                        currentUserIndex = -1;
                        Console.WriteLine("Ви вийшли з облікового запису.");
                        return true;
                    case "0":
                        return ConfirmExitIfUnsaved();
                    default:
                        Console.WriteLine("Невірний пункт меню. Оберіть від 0 до 14.");
                        return true;
                }
            }
            else
            {
                Console.WriteLine("1 - Показати всі записи");
                Console.WriteLine("2 - Пошук запчастин");
                Console.WriteLine("3 - Зведена таблиця (категорії / полиці)");
                Console.WriteLine("4 - Дослід із кодами символів та UTF-8");
                Console.WriteLine("5 - Змінити пароль");
                Console.WriteLine("6 - Вийти з облікового запису");
                Console.WriteLine("0 - Вихід із програми");
                Console.Write("Оберіть пункт меню (0 - 6): ");

                string choice = ReadLineSafe();
                switch (choice)
                {
                    case "1":
                        ShowAllRecords();
                        return true;
                    case "2":
                        SearchRecords();
                        return true;
                    case "3":
                        ShowPivotTable();
                        return true;
                    case "4":
                        RunEncodingExperiment();
                        return true;
                    case "5":
                        ChangePassword();
                        return true;
                    case "6":
                        currentUserIndex = -1;
                        Console.WriteLine("Ви вийшли з облікового запису.");
                        return true;
                    case "0":
                        return ConfirmExitIfUnsaved();
                    default:
                        Console.WriteLine("Невірний пункт меню. Оберіть від 0 до 6.");
                        return true;
                }
            }
        }

        static void CsvMenu()
        {
            Console.WriteLine();
            Console.WriteLine("=== ОБМІН ДАНИМИ У ФОРМАТІ CSV ===");
            Console.WriteLine("1 - Експортувати записи у CSV (records.csv)");
            Console.WriteLine("2 - Імпортувати записи з CSV (records.csv)");
            Console.WriteLine("0 - Повернутися в головне меню");
            Console.Write("Оберіть дію (0 - 2): ");
            string choice = ReadLineSafe();

            if (choice == "1")
            {
                ExportCsv();
            }
            else if (choice == "2")
            {
                ImportCsv();
            }
            else if (choice != "0")
            {
                Console.WriteLine("Невірний вибір.");
            }
        }

        static string Escape(string value)
        {
            if (value == null)
            {
                return "";
            }
            bool needQuotes = value.Contains(CsvSeparator) || value.Contains("\"") || value.Contains("\n") || value.Contains("\r");
            if (!needQuotes)
            {
                return value;
            }
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        static void ExportCsv()
        {
            Console.WriteLine();
            Console.WriteLine("--- Експорт у CSV ---");

            string[] lines = new string[recordCount + 1];
            lines[0] = string.Join(CsvSeparator, "Артикул", "Назва", "ID_категорії", "Кількість", "Ціна", "Полиця");

            for (int i = 0; i < recordCount; i++)
            {
                lines[i + 1] = string.Join(CsvSeparator,
                    Escape(partCodes[i]),
                    Escape(partNames[i]),
                    partCategoryIds[i].ToString(CultureInfo.InvariantCulture),
                    partQuantities[i].ToString(CultureInfo.InvariantCulture),
                    partPrices[i].ToString("F2", CultureInfo.InvariantCulture),
                    Escape(partShelves[i]));
            }

            try
            {
                File.WriteAllLines(CsvFilePath, lines, Encoding.UTF8);
                Console.WriteLine("Вивантажено записів: " + recordCount);
                Console.WriteLine("Файл: " + CsvFilePath);
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Помилка: папку для збереження файлу не знайдено.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Помилка: немає прав доступу на запис файлу.");
            }
            catch (IOException e)
            {
                Console.WriteLine("Не вдалося записати файл: " + e.Message);
                Console.WriteLine("Можливо, файл відкритий в Excel.");
            }
        }

        static string[] SplitCsvLine(string line, char sep)
        {
            string[] temp = new string[20];
            int count = 0;
            StringBuilder current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == sep)
                    {
                        if (count < temp.Length)
                        {
                            temp[count] = current.ToString();
                            count++;
                        }
                        current.Clear();
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
            }

            if (count < temp.Length)
            {
                temp[count] = current.ToString();
                count++;
            }

            string[] result = new string[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = temp[i];
            }
            return result;
        }

        static void ImportCsv()
        {
            Console.WriteLine();
            Console.WriteLine("--- Імпорт із CSV ---");
            Console.WriteLine("Оберіть режим імпорту:");
            Console.WriteLine("1 - Додати прочитане до наявних записів");
            Console.WriteLine("2 - Замінити все сховище даними з файлу");
            Console.WriteLine("0 - Скасувати");
            Console.Write("Ваш вибір (0 - 2): ");
            string importMode = ReadLineSafe();

            if (importMode == "0")
            {
                Console.WriteLine("Імпорт скасовано.");
                return;
            }
            if (importMode != "1" && importMode != "2")
            {
                Console.WriteLine("Невірний вибір режиму.");
                return;
            }

            string[] lines;
            try
            {
                lines = File.ReadAllLines(CsvFilePath, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("Помилка: файл records.csv не знайдено за шляхом " + CsvFilePath);
                return;
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Помилка: папку з файлом не знайдено.");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Помилка: немає прав доступу для читання файлу records.csv.");
                return;
            }
            catch (IOException e)
            {
                Console.WriteLine("Помилка читання файлу: " + e.Message);
                Console.WriteLine("Можливо, файл відкритий в Excel.");
                return;
            }

            if (lines.Length == 0)
            {
                Console.WriteLine("Файл CSV порожній.");
                return;
            }

            if (importMode == "2")
            {
                recordCount = 0;
            }

            int startLine = 0;
            string[] firstParts = SplitCsvLine(lines[0], CsvSeparator[0]);
            int dummyCat;
            if (firstParts.Length >= 3 && !int.TryParse(firstParts[2].Trim(), out dummyCat))
            {
                startLine = 1;
            }

            int totalRead = 0;
            int accepted = 0;
            int rejected = 0;
            int overflowSkipped = 0;
            string[] rejectReasons = new string[lines.Length];

            for (int i = startLine; i < lines.Length; i++)
            {
                string rawLine = lines[i];
                if (string.IsNullOrWhiteSpace(rawLine))
                {
                    continue;
                }

                totalRead++;
                int lineNumber = i + 1;
                string[] parts = SplitCsvLine(rawLine, CsvSeparator[0]);

                if (parts.Length != 6)
                {
                    rejectReasons[rejected] = "рядок " + lineNumber + ": полів " + parts.Length + " замість 6";
                    rejected++;
                    continue;
                }

                string code = parts[0].Trim();
                string name = parts[1].Trim();
                string catStr = parts[2].Trim();
                string qtyStr = parts[3].Trim();
                string priceStr = parts[4].Trim();
                string shelf = parts[5].Trim();

                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(shelf))
                {
                    rejectReasons[rejected] = "рядок " + lineNumber + ": порожній артикул, назва або полиця";
                    rejected++;
                    continue;
                }

                if (code.Contains("|") || name.Contains("|") || shelf.Contains("|"))
                {
                    rejectReasons[rejected] = "рядок " + lineNumber + ": містить заборонений символ '|'";
                    rejected++;
                    continue;
                }

                int catId;
                if (!int.TryParse(catStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out catId))
                {
                    rejectReasons[rejected] = "рядок " + lineNumber + ": ID категорії «" + catStr + "» не є числом";
                    rejected++;
                    continue;
                }

                if (FindCategoryIndexById(catId) == -1)
                {
                    rejectReasons[rejected] = "рядок " + lineNumber + ": категорії з ID " + catId + " не існує";
                    rejected++;
                    continue;
                }

                int qty;
                if (!int.TryParse(qtyStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out qty) || qty < 0)
                {
                    rejectReasons[rejected] = "рядок " + lineNumber + ": кількість «" + qtyStr + "» не є невід'ємним числом";
                    rejected++;
                    continue;
                }

                decimal price;
                if (!decimal.TryParse(priceStr, NumberStyles.Number, CultureInfo.InvariantCulture, out price) || price <= 0m)
                {
                    rejectReasons[rejected] = "рядок " + lineNumber + ": ціна «" + priceStr + "» не є коректним числом";
                    rejected++;
                    continue;
                }

                int existingIdx = FindRecordByCode(code);
                if (existingIdx != -1)
                {
                    partNames[existingIdx] = name;
                    partCategoryIds[existingIdx] = catId;
                    partQuantities[existingIdx] = qty;
                    partPrices[existingIdx] = price;
                    partShelves[existingIdx] = shelf;
                    accepted++;
                }
                else
                {
                    if (recordCount >= MaxRecords)
                    {
                        overflowSkipped++;
                        rejectReasons[rejected] = "рядок " + lineNumber + ": переповнення сховища (ліміт " + MaxRecords + " записів)";
                        rejected++;
                        continue;
                    }

                    partCodes[recordCount] = code;
                    partNames[recordCount] = name;
                    partCategoryIds[recordCount] = catId;
                    partQuantities[recordCount] = qty;
                    partPrices[recordCount] = price;
                    partShelves[recordCount] = shelf;
                    recordCount++;
                    accepted++;
                }
            }

            if (accepted > 0 || importMode == "2")
            {
                hasUnsavedChanges = true;
            }

            Console.WriteLine();
            Console.WriteLine("Прочитано рядків: " + totalRead);
            Console.WriteLine("Прийнято: " + accepted);
            Console.WriteLine("Відкинуто: " + rejected);
            if (overflowSkipped > 0)
            {
                Console.WriteLine("Увага! Залишилося поза межами сховища через ліміт (" + MaxRecords + "): " + overflowSkipped);
            }
            for (int r = 0; r < rejected; r++)
            {
                Console.WriteLine("  " + rejectReasons[r]);
            }
        }

        static bool ConfirmExitIfUnsaved()
        {
            if (!hasUnsavedChanges)
            {
                return false;
            }

            Console.WriteLine();
            Console.WriteLine("Увага! Є незбережені зміни у даних складу.");
            Console.Write("Зберегти перед виходом? (1 - Так, 2 - Ні, вийти без збереження, 0 - Скасувати вихід): ");
            string ans = ReadLineSafe();

            if (ans == "1")
            {
                SaveAllData();
                return false;
            }
            if (ans == "2")
            {
                return false;
            }

            Console.WriteLine("Вихід скасовано.");
            return true;
        }

        static void ChangePassword()
        {
            Console.WriteLine();
            Console.WriteLine("--- Зміна пароля ---");
            Console.Write("Поточний пароль: ");
            string oldPass = ReadMaskedPassword();

            if (oldPass != userPasswords[currentUserIndex])
            {
                Console.WriteLine("Помилка: невірний поточний пароль.");
                return;
            }

            Console.Write("Новий пароль (мін. 4 символи): ");
            string newPass = ReadMaskedPassword();
            if (newPass.Length < 4 || newPass.Contains("|"))
            {
                Console.WriteLine("Помилка: пароль має містити щонайменше 4 символи і не містити '|'.");
                return;
            }

            userPasswords[currentUserIndex] = newPass;
            SaveUsersToFile(true);
            Console.WriteLine("Пароль успішно змінено.");
        }

        static void ShowAllRecords()
        {
            Console.WriteLine();
            Console.WriteLine("=== СПИСОК ЗАПЧАСТИН НА СКЛАДІ ===");

            if (recordCount == 0)
            {
                Console.WriteLine("Склад порожній. Додайте записи або завантажте з файлу.");
                return;
            }

            PrintTableHeader();
            decimal totalStockValue = 0m;
            int totalItems = 0;

            for (int i = 0; i < recordCount; i++)
            {
                decimal rowSum = partQuantities[i] * partPrices[i];
                totalStockValue += rowSum;
                totalItems += partQuantities[i];
                PrintRecordRow(i);
            }

            PrintTableFooter();
            Console.WriteLine("Усього позицій: " + recordCount + " | Загальна кількість одиниць: " + totalItems + " | Загальна вартість: " + totalStockValue.ToString("F2") + " грн");
        }

        static void PrintTableHeader()
        {
            Console.WriteLine(new string('-', 106));
            Console.WriteLine(string.Format("{0,-4} | {1,-12} | {2,-26} | {3,-18} | {4,6} | {5,11} | {6,-8}",
                "№", "Артикул", "Назва запчастини", "Категорія", "К-сть", "Ціна (грн)", "Полиця"));
            Console.WriteLine(new string('-', 106));
        }

        static void PrintRecordRow(int index)
        {
            string catName = GetCategoryNameById(partCategoryIds[index]);
            Console.WriteLine(string.Format("{0,-4} | {1,-12} | {2,-26} | {3,-18} | {4,6} | {5,11:F2} | {6,-8}",
                index + 1,
                Truncate(partCodes[index], 12),
                Truncate(partNames[index], 26),
                Truncate(catName, 18),
                partQuantities[index],
                partPrices[index],
                Truncate(partShelves[index], 8)));
        }

        static void PrintTableFooter()
        {
            Console.WriteLine(new string('-', 106));
        }

        static void AddRecord()
        {
            Console.WriteLine();
            Console.WriteLine("--- Додавання нової запчастини ---");

            if (recordCount >= MaxRecords)
            {
                Console.WriteLine("Помилка: склад заповнений (максимум " + MaxRecords + " записів).");
                return;
            }

            string code = ReadNonEmptyText("Введіть артикул (наприклад, BRK-101): ");
            if (FindRecordByCode(code) != -1)
            {
                Console.WriteLine("Помилка: запчастина з таким артикулом уже існує.");
                return;
            }

            string name = ReadNonEmptyText("Введіть назву запчастини: ");

            ShowCategoriesList();
            int catId = ReadValidCategoryId("Введіть ID категорії: ");

            int qty = ReadIntInRange("Введіть кількість на складі (0 - 100000): ", 0, 100000);
            decimal price = ReadDecimalInRange("Введіть ціну за одиницю (грн): ", 0.01m, 10000000m);
            string shelf = ReadNonEmptyText("Введіть номер полиці (наприклад, A-01): ");

            partCodes[recordCount] = code;
            partNames[recordCount] = name;
            partCategoryIds[recordCount] = catId;
            partQuantities[recordCount] = qty;
            partPrices[recordCount] = price;
            partShelves[recordCount] = shelf;
            recordCount++;

            hasUnsavedChanges = true;
            Console.WriteLine("Запис успішно додано.");
        }

        static void SearchRecords()
        {
            Console.WriteLine();
            Console.WriteLine("--- Пошук запчастин ---");
            Console.WriteLine("1 - За назвою або артикулом");
            Console.WriteLine("2 - За категорією");
            Console.WriteLine("3 - За полицею");
            Console.Write("Оберіть критерій пошуку (1 - 3): ");
            string mode = ReadLineSafe();

            if (recordCount == 0)
            {
                Console.WriteLine("Склад порожній.");
                return;
            }

            int found = 0;

            if (mode == "1")
            {
                string query = ReadNonEmptyText("Введіть текст для пошуку: ").ToLowerInvariant();
                PrintTableHeader();
                for (int i = 0; i < recordCount; i++)
                {
                    if (partNames[i].ToLowerInvariant().Contains(query) || partCodes[i].ToLowerInvariant().Contains(query))
                    {
                        PrintRecordRow(i);
                        found++;
                    }
                }
                PrintTableFooter();
            }
            else if (mode == "2")
            {
                ShowCategoriesList();
                int catId = ReadValidCategoryId("Введіть ID категорії: ");
                PrintTableHeader();
                for (int i = 0; i < recordCount; i++)
                {
                    if (partCategoryIds[i] == catId)
                    {
                        PrintRecordRow(i);
                        found++;
                    }
                }
                PrintTableFooter();
            }
            else if (mode == "3")
            {
                string shelf = ReadNonEmptyText("Введіть полицю: ").ToLowerInvariant();
                PrintTableHeader();
                for (int i = 0; i < recordCount; i++)
                {
                    if (partShelves[i].ToLowerInvariant().Contains(shelf))
                    {
                        PrintRecordRow(i);
                        found++;
                    }
                }
                PrintTableFooter();
            }
            else
            {
                Console.WriteLine("Невірний критерій пошуку.");
                return;
            }

            Console.WriteLine("Знайдено записів: " + found);
        }

        static void EditRecord()
        {
            Console.WriteLine();
            Console.WriteLine("--- Редагування запису ---");

            if (recordCount == 0)
            {
                Console.WriteLine("Немає записів для редагування.");
                return;
            }

            ShowAllRecords();
            int num = ReadIntInRange("Введіть номер запису (1 - " + recordCount + "): ", 1, recordCount);
            int idx = num - 1;

            Console.WriteLine("Редагування: " + partCodes[idx] + " - " + partNames[idx]);
            Console.WriteLine("Натисніть Enter, щоб залишити поточне значення без змін.");

            Console.Write("Новий артикул [" + partCodes[idx] + "]: ");
            string newCode = ReadLineSafe();
            if (!string.IsNullOrWhiteSpace(newCode) && !newCode.Contains("|"))
            {
                int existing = FindRecordByCode(newCode);
                if (existing == -1 || existing == idx)
                {
                    partCodes[idx] = newCode;
                }
                else
                {
                    Console.WriteLine("Артикул зайнятий, залишено попередній.");
                }
            }

            Console.Write("Нова назва [" + partNames[idx] + "]: ");
            string newName = ReadLineSafe();
            if (!string.IsNullOrWhiteSpace(newName) && !newName.Contains("|"))
            {
                partNames[idx] = newName;
            }

            ShowCategoriesList();
            Console.Write("Новий ID категорії [" + partCategoryIds[idx] + "]: ");
            string newCatStr = ReadLineSafe();
            if (!string.IsNullOrWhiteSpace(newCatStr))
            {
                int parsedCat;
                if (int.TryParse(newCatStr, out parsedCat) && FindCategoryIndexById(parsedCat) != -1)
                {
                    partCategoryIds[idx] = parsedCat;
                }
                else
                {
                    Console.WriteLine("Невірний ID категорії, залишено попередній.");
                }
            }

            Console.Write("Нова кількість [" + partQuantities[idx] + "]: ");
            string newQtyStr = ReadLineSafe();
            if (!string.IsNullOrWhiteSpace(newQtyStr))
            {
                int parsedQty;
                if (int.TryParse(newQtyStr, out parsedQty) && parsedQty >= 0 && parsedQty <= 100000)
                {
                    partQuantities[idx] = parsedQty;
                }
                else
                {
                    Console.WriteLine("Невірна кількість, залишено попередню.");
                }
            }

            Console.Write("Нова ціна [" + partPrices[idx].ToString("F2") + "]: ");
            string newPriceStr = ReadLineSafe();
            if (!string.IsNullOrWhiteSpace(newPriceStr))
            {
                decimal parsedPrice;
                if (TryParseDecimalFlexible(newPriceStr, out parsedPrice) && parsedPrice >= 0.01m && parsedPrice <= 10000000m)
                {
                    partPrices[idx] = parsedPrice;
                }
                else
                {
                    Console.WriteLine("Невірна ціна, залишено попередню.");
                }
            }

            Console.Write("Нова полиця [" + partShelves[idx] + "]: ");
            string newShelf = ReadLineSafe();
            if (!string.IsNullOrWhiteSpace(newShelf) && !newShelf.Contains("|"))
            {
                partShelves[idx] = newShelf;
            }

            hasUnsavedChanges = true;
            Console.WriteLine("Запис оновлено.");
        }

        static void DeleteRecord()
        {
            Console.WriteLine();
            Console.WriteLine("--- Видалення запису ---");

            if (recordCount == 0)
            {
                Console.WriteLine("Немає записів для видалення.");
                return;
            }

            ShowAllRecords();
            int num = ReadIntInRange("Введіть номер запису для видалення (1 - " + recordCount + "): ", 1, recordCount);
            int idx = num - 1;

            Console.Write("Видалити «" + partNames[idx] + "»? (1 - Так, 0 - Ні): ");
            if (ReadLineSafe() != "1")
            {
                Console.WriteLine("Видалення скасовано.");
                return;
            }

            for (int i = idx; i < recordCount - 1; i++)
            {
                partCodes[i] = partCodes[i + 1];
                partNames[i] = partNames[i + 1];
                partCategoryIds[i] = partCategoryIds[i + 1];
                partQuantities[i] = partQuantities[i + 1];
                partPrices[i] = partPrices[i + 1];
                partShelves[i] = partShelves[i + 1];
            }

            recordCount--;
            partCodes[recordCount] = "";
            partNames[recordCount] = "";
            partCategoryIds[recordCount] = 0;
            partQuantities[recordCount] = 0;
            partPrices[recordCount] = 0m;
            partShelves[recordCount] = "";

            hasUnsavedChanges = true;
            Console.WriteLine("Запис видалено.");
        }

        static void ShowPivotTable()
        {
            Console.WriteLine();
            Console.WriteLine("=== ЗВЕДЕНА ТАБЛИЦЯ: КАТЕГОРІЇ / ПОЛИЦІ (КІЛЬКІСТЬ ОДИНИЦЬ) ===");

            if (recordCount == 0)
            {
                Console.WriteLine("Немає даних для побудови зведеної таблиці.");
                return;
            }

            string[] uniqueShelves = new string[MaxRecords];
            int shelfCount = 0;

            for (int i = 0; i < recordCount; i++)
            {
                string shelf = partShelves[i];
                bool exists = false;
                for (int j = 0; j < shelfCount; j++)
                {
                    if (string.Equals(uniqueShelves[j], shelf, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    uniqueShelves[shelfCount] = shelf;
                    shelfCount++;
                }
            }

            Console.Write(string.Format("{0,-22} |", "Категорія \\ Полиця"));
            for (int s = 0; s < shelfCount; s++)
            {
                Console.Write(string.Format(" {0,8} |", Truncate(uniqueShelves[s], 8)));
            }
            Console.WriteLine(string.Format(" {0,10}", "Разом"));
            Console.WriteLine(new string('-', 24 + shelfCount * 11 + 12));

            int[] colTotals = new int[shelfCount];
            int grandTotalByRows = 0;

            for (int c = 0; c < categoryCount; c++)
            {
                int catId = categoryIds[c];
                int rowTotal = 0;
                Console.Write(string.Format("{0,-22} |", Truncate(categoryNames[c], 22)));

                for (int s = 0; s < shelfCount; s++)
                {
                    int cellSum = 0;
                    for (int r = 0; r < recordCount; r++)
                    {
                        if (partCategoryIds[r] == catId &&
                            string.Equals(partShelves[r], uniqueShelves[s], StringComparison.OrdinalIgnoreCase))
                        {
                            cellSum += partQuantities[r];
                        }
                    }
                    Console.Write(string.Format(" {0,8} |", cellSum));
                    rowTotal += cellSum;
                    colTotals[s] += cellSum;
                }

                grandTotalByRows += rowTotal;
                Console.WriteLine(string.Format(" {0,10}", rowTotal));
            }

            Console.WriteLine(new string('-', 24 + shelfCount * 11 + 12));
            Console.Write(string.Format("{0,-22} |", "Разом по полицях"));
            for (int s = 0; s < shelfCount; s++)
            {
                Console.Write(string.Format(" {0,8} |", colTotals[s]));
            }
            Console.WriteLine(string.Format(" {0,10}", grandTotalByRows));
        }

        static void SortRecordsMenu()
        {
            Console.WriteLine();
            Console.WriteLine("--- Сортування записів ---");
            Console.WriteLine("1 - За назвою (А -> Я)");
            Console.WriteLine("2 - За ціною (від дешевших до дорожчих)");
            Console.WriteLine("3 - За кількістю (від більшої до меншої)");
            Console.Write("Оберіть спосіб сортування (1 - 3): ");
            string mode = ReadLineSafe();

            if (recordCount < 2)
            {
                Console.WriteLine("Недостатньо записів для сортування.");
                return;
            }

            if (mode != "1" && mode != "2" && mode != "3")
            {
                Console.WriteLine("Невірний вибір.");
                return;
            }

            for (int i = 0; i < recordCount - 1; i++)
            {
                for (int j = 0; j < recordCount - i - 1; j++)
                {
                    bool needSwap = false;
                    if (mode == "1")
                    {
                        needSwap = string.Compare(partNames[j], partNames[j + 1], StringComparison.CurrentCultureIgnoreCase) > 0;
                    }
                    else if (mode == "2")
                    {
                        needSwap = partPrices[j] > partPrices[j + 1];
                    }
                    else if (mode == "3")
                    {
                        needSwap = partQuantities[j] < partQuantities[j + 1];
                    }

                    if (needSwap)
                    {
                        SwapRecords(j, j + 1);
                    }
                }
            }

            hasUnsavedChanges = true;
            Console.WriteLine("Список відсортовано.");
            ShowAllRecords();
        }

        static void SwapRecords(int a, int b)
        {
            string tmpCode = partCodes[a];
            partCodes[a] = partCodes[b];
            partCodes[b] = tmpCode;

            string tmpName = partNames[a];
            partNames[a] = partNames[b];
            partNames[b] = tmpName;

            int tmpCat = partCategoryIds[a];
            partCategoryIds[a] = partCategoryIds[b];
            partCategoryIds[b] = tmpCat;

            int tmpQty = partQuantities[a];
            partQuantities[a] = partQuantities[b];
            partQuantities[b] = tmpQty;

            decimal tmpPrice = partPrices[a];
            partPrices[a] = partPrices[b];
            partPrices[b] = tmpPrice;

            string tmpShelf = partShelves[a];
            partShelves[a] = partShelves[b];
            partShelves[b] = tmpShelf;
        }

        static void SaveAllData()
        {
            Console.WriteLine();
            Console.WriteLine("--- Збереження даних у файли ---");
            SaveCategoriesToFile(false);
            SaveUsersToFile(false);
            SaveRecordsToFile(false);
            hasUnsavedChanges = false;
        }

        static void SaveRecordsToFile(bool silent)
        {
            try
            {
                string[] lines = new string[recordCount];
                for (int i = 0; i < recordCount; i++)
                {
                    lines[i] = partCodes[i] + "|" +
                               partNames[i] + "|" +
                               partCategoryIds[i].ToString(CultureInfo.InvariantCulture) + "|" +
                               partQuantities[i].ToString(CultureInfo.InvariantCulture) + "|" +
                               partPrices[i].ToString(CultureInfo.InvariantCulture) + "|" +
                               partShelves[i];
                }
                File.WriteAllLines(RecordsFilePath, lines, Encoding.UTF8);
                if (!silent)
                {
                    Console.WriteLine("Записи складу збережено (" + recordCount + " шт.) -> " + RecordsFilePath);
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка збереження records.txt: " + ex.Message);
            }
        }

        static void LoadRecordsFromFile(bool silent)
        {
            if (!File.Exists(RecordsFilePath))
            {
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(RecordsFilePath, Encoding.UTF8);
                int loaded = 0;

                for (int i = 0; i < lines.Length && loaded < MaxRecords; i++)
                {
                    string line = lines[i].Trim();
                    if (string.IsNullOrEmpty(line))
                    {
                        continue;
                    }

                    string[] parts = line.Split('|');
                    if (parts.Length != 6)
                    {
                        continue;
                    }

                    int catId;
                    int qty;
                    decimal price;

                    if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out catId) ||
                        !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out qty) ||
                        !decimal.TryParse(parts[4], NumberStyles.Number, CultureInfo.InvariantCulture, out price))
                    {
                        continue;
                    }

                    if (FindCategoryIndexById(catId) == -1)
                    {
                        catId = categoryCount > 0 ? categoryIds[0] : 1;
                    }

                    partCodes[loaded] = parts[0];
                    partNames[loaded] = parts[1];
                    partCategoryIds[loaded] = catId;
                    partQuantities[loaded] = qty;
                    partPrices[loaded] = price;
                    partShelves[loaded] = parts[5];
                    loaded++;
                }

                recordCount = loaded;
                if (!silent)
                {
                    Console.WriteLine("Завантажено записів складу: " + recordCount);
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка читання records.txt: " + ex.Message);
            }
        }

        static void SaveCategoriesToFile(bool silent)
        {
            try
            {
                string[] lines = new string[categoryCount];
                for (int i = 0; i < categoryCount; i++)
                {
                    lines[i] = categoryIds[i].ToString(CultureInfo.InvariantCulture) + "|" + categoryNames[i];
                }
                File.WriteAllLines(CategoriesFilePath, lines, Encoding.UTF8);
                if (!silent)
                {
                    Console.WriteLine("Категорії збережено (" + categoryCount + " шт.) -> " + CategoriesFilePath);
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка збереження categories.txt: " + ex.Message);
            }
        }

        static void LoadCategoriesFromFile(bool silent)
        {
            if (!File.Exists(CategoriesFilePath))
            {
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(CategoriesFilePath, Encoding.UTF8);
                int loaded = 0;

                for (int i = 0; i < lines.Length && loaded < MaxCategories; i++)
                {
                    string line = lines[i].Trim();
                    if (string.IsNullOrEmpty(line))
                    {
                        continue;
                    }

                    string[] parts = line.Split('|');
                    int id;
                    if (parts.Length == 2 && int.TryParse(parts[0], out id) && !string.IsNullOrWhiteSpace(parts[1]))
                    {
                        categoryIds[loaded] = id;
                        categoryNames[loaded] = parts[1];
                        loaded++;
                    }
                }

                if (loaded > 0)
                {
                    categoryCount = loaded;
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка читання categories.txt: " + ex.Message);
            }
        }

        static void SaveUsersToFile(bool silent)
        {
            try
            {
                string[] lines = new string[userCount];
                for (int i = 0; i < userCount; i++)
                {
                    lines[i] = userLogins[i] + "|" + userPasswords[i] + "|" + userFullNames[i] + "|" + userRoles[i];
                }
                File.WriteAllLines(UsersFilePath, lines, Encoding.UTF8);
                if (!silent)
                {
                    Console.WriteLine("Користувачів збережено (" + userCount + " шт.) -> " + UsersFilePath);
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка збереження users.txt: " + ex.Message);
            }
        }

        static void LoadUsersFromFile(bool silent)
        {
            if (!File.Exists(UsersFilePath))
            {
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(UsersFilePath, Encoding.UTF8);
                int loaded = 0;

                for (int i = 0; i < lines.Length && loaded < MaxUsers; i++)
                {
                    string line = lines[i].Trim();
                    if (string.IsNullOrEmpty(line))
                    {
                        continue;
                    }

                    string[] parts = line.Split('|');
                    if (parts.Length == 4 && !string.IsNullOrWhiteSpace(parts[0]))
                    {
                        userLogins[loaded] = parts[0];
                        userPasswords[loaded] = parts[1];
                        userFullNames[loaded] = parts[2];
                        userRoles[loaded] = parts[3];
                        loaded++;
                    }
                }

                if (loaded > 0)
                {
                    userCount = loaded;
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка читання users.txt: " + ex.Message);
            }
        }

        static void SeedTestData()
        {
            if (categoryCount == 0)
            {
                InitDefaultCategories();
            }

            recordCount = 0;

            AddSeedItem("ENG-001", "Масляний фільтр, Bosch", categoryIds[0], 25, 320.50m, "A-01");
            AddSeedItem("BRK-104", "Гальмівні колодки; передні", categoryIds[categoryCount > 1 ? 1 : 0], 14, 1150.00m, "B-03");
            AddSeedItem("SUS-210", "Амортизатор \"KYB\" передній", categoryIds[categoryCount > 2 ? 2 : 0], 8, 2450.00m, "C-02");
            AddSeedItem("ELC-305", "Свічка запалювання NGK", categoryIds[categoryCount > 3 ? 3 : 0], 40, 210.00m, "A-04");
            AddSeedItem("ENG-019", "Ремінь ГРМ Gates", categoryIds[0], 11, 890.00m, "A-02");
            AddSeedItem("BRK-118", "Гальмівний диск вентильований", categoryIds[categoryCount > 1 ? 1 : 0], 6, 1780.00m, "B-01");

            hasUnsavedChanges = true;
            Console.WriteLine("Склад заповнено тестовими даними (" + recordCount + " записів).");
            ShowAllRecords();
        }

        static void AddSeedItem(string code, string name, int catId, int qty, decimal price, string shelf)
        {
            if (recordCount >= MaxRecords)
            {
                return;
            }
            partCodes[recordCount] = code;
            partNames[recordCount] = name;
            partCategoryIds[recordCount] = catId;
            partQuantities[recordCount] = qty;
            partPrices[recordCount] = price;
            partShelves[recordCount] = shelf;
            recordCount++;
        }

        static void ManageCategoriesMenu()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("=== ДОВІДНИК КАТЕГОРІЙ ===");
                ShowCategoriesList();
                Console.WriteLine("1 - Додати категорію");
                Console.WriteLine("2 - Редагувати назву категорії");
                Console.WriteLine("3 - Видалити категорію");
                Console.WriteLine("0 - Повернутися в головне меню");
                Console.Write("Оберіть дію (0 - 3): ");
                string choice = ReadLineSafe();

                if (choice == "1")
                {
                    if (categoryCount >= MaxCategories)
                    {
                        Console.WriteLine("Досягнуто максимум категорій.");
                        continue;
                    }
                    string newCatName = ReadNonEmptyText("Введіть назву нової категорії: ");
                    int nextId = 1;
                    for (int i = 0; i < categoryCount; i++)
                    {
                        if (categoryIds[i] >= nextId)
                        {
                            nextId = categoryIds[i] + 1;
                        }
                    }
                    categoryIds[categoryCount] = nextId;
                    categoryNames[categoryCount] = newCatName;
                    categoryCount++;
                    hasUnsavedChanges = true;
                    Console.WriteLine("Категорію додано.");
                }
                else if (choice == "2")
                {
                    if (categoryCount == 0)
                    {
                        continue;
                    }
                    int id = ReadValidCategoryId("Введіть ID категорії для редагування: ");
                    int idx = FindCategoryIndexById(id);
                    string updatedName = ReadNonEmptyText("Введіть нову назву: ");
                    categoryNames[idx] = updatedName;
                    hasUnsavedChanges = true;
                    Console.WriteLine("Назву категорії оновлено.");
                }
                else if (choice == "3")
                {
                    if (categoryCount <= 1)
                    {
                        Console.WriteLine("Не можна видалити останню категорію.");
                        continue;
                    }
                    int id = ReadValidCategoryId("Введіть ID категорії для видалення: ");
                    bool usedInRecords = false;
                    for (int i = 0; i < recordCount; i++)
                    {
                        if (partCategoryIds[i] == id)
                        {
                            usedInRecords = true;
                            break;
                        }
                    }
                    if (usedInRecords)
                    {
                        Console.WriteLine("Помилка: категорія використовується в записах складу.");
                        continue;
                    }
                    int idx = FindCategoryIndexById(id);
                    for (int i = idx; i < categoryCount - 1; i++)
                    {
                        categoryIds[i] = categoryIds[i + 1];
                        categoryNames[i] = categoryNames[i + 1];
                    }
                    categoryCount--;
                    hasUnsavedChanges = true;
                    Console.WriteLine("Категорію видалено.");
                }
                else if (choice == "0")
                {
                    break;
                }
                else
                {
                    Console.WriteLine("Невірний вибір.");
                }
            }
        }

        static void ShowCategoriesList()
        {
            Console.WriteLine("Доступні категорії:");
            for (int i = 0; i < categoryCount; i++)
            {
                Console.WriteLine("  [" + categoryIds[i] + "] " + categoryNames[i]);
            }
        }

        static void RunEncodingExperiment()
        {
            Console.WriteLine();
            Console.WriteLine("=== ДОСЛІД ІЗ КОДАМИ СИМВОЛІВ ТА UTF-8 ===");
            string sample = ReadNonEmptyText("Введіть слово або фразу (наприклад, Запчастина №1): ");

            Console.WriteLine("Довжина рядка у символах (char): " + sample.Length);
            byte[] utf8Bytes = Encoding.UTF8.GetBytes(sample);
            Console.WriteLine("Розмір у байтах (UTF-8): " + utf8Bytes.Length);
            Console.WriteLine();
            Console.WriteLine(string.Format("{0,-8} | {1,-10} | {2,-10} | {3}", "Символ", "Код (Dec)", "Код (Hex)", "Байти UTF-8"));
            Console.WriteLine(new string('-', 52));

            for (int i = 0; i < sample.Length; i++)
            {
                char ch = sample[i];
                byte[] charBytes = Encoding.UTF8.GetBytes(new char[] { ch });
                string hexBytes = "";
                for (int b = 0; b < charBytes.Length; b++)
                {
                    hexBytes += charBytes[b].ToString("X2") + " ";
                }
                Console.WriteLine(string.Format("{0,-8} | {1,-10} | U+{2,-8} | {3}",
                    ch,
                    (int)ch,
                    ((int)ch).ToString("X4"),
                    hexBytes.Trim()));
            }
        }

        static void InitDefaultCategories()
        {
            categoryCount = 0;
            categoryIds[0] = 1;
            categoryNames[0] = "Двигун та фільтри";
            categoryIds[1] = 2;
            categoryNames[1] = "Гальмівна система";
            categoryIds[2] = 3;
            categoryNames[2] = "Підвіска та рульове";
            categoryIds[3] = 4;
            categoryNames[3] = "Електрика та запалювання";
            categoryCount = 4;
        }

        static void InitDefaultUsers()
        {
            userCount = 0;
            userLogins[0] = "admin";
            userPasswords[0] = "admin123";
            userFullNames[0] = "Головний адміністратор";
            userRoles[0] = "адміністратор";

            userLogins[1] = "user";
            userPasswords[1] = "user123";
            userFullNames[1] = "Комірник складу";
            userRoles[1] = "користувач";

            userCount = 2;
        }

        static int FindUserIndex(string login)
        {
            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(userLogins[i], login, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        static int FindRecordByCode(string code)
        {
            for (int i = 0; i < recordCount; i++)
            {
                if (string.Equals(partCodes[i], code, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        static int FindCategoryIndexById(int id)
        {
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryIds[i] == id)
                {
                    return i;
                }
            }
            return -1;
        }

        static string GetCategoryNameById(int id)
        {
            int idx = FindCategoryIndexById(id);
            return idx != -1 ? categoryNames[idx] : "Невідома";
        }

        static string ReadLineSafe()
        {
            string? input = Console.ReadLine();
            return input == null ? "" : input.Trim();
        }

        static string ReadNonEmptyText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = ReadLineSafe();
                if (!string.IsNullOrWhiteSpace(value) && !value.Contains("|"))
                {
                    return value;
                }
                Console.WriteLine("Помилка: значення не може бути порожнім або містити символ '|'.");
            }
        }

        static int ReadIntInRange(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string raw = ReadLineSafe();
                int result;
                if (int.TryParse(raw, out result) && result >= min && result <= max)
                {
                    return result;
                }
                Console.WriteLine("Помилка: введіть ціле число від " + min + " до " + max + ".");
            }
        }

        static decimal ReadDecimalInRange(string prompt, decimal min, decimal max)
        {
            while (true)
            {
                Console.Write(prompt);
                string raw = ReadLineSafe();
                decimal result;
                if (TryParseDecimalFlexible(raw, out result) && result >= min && result <= max)
                {
                    return result;
                }
                Console.WriteLine("Помилка: введіть коректне число від " + min + " до " + max + ".");
            }
        }

        static bool TryParseDecimalFlexible(string raw, out decimal result)
        {
            string normalized = raw.Replace(',', '.');
            return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out result);
        }

        static int ReadValidCategoryId(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string raw = ReadLineSafe();
                int id;
                if (int.TryParse(raw, out id) && FindCategoryIndexById(id) != -1)
                {
                    return id;
                }
                Console.WriteLine("Помилка: категорії з таким ID не існує.");
            }
        }

        static string ReadMaskedPassword()
        {
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                ConsoleKeyInfo keyInfo = Console.ReadKey(true);
                if (keyInfo.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    break;
                }
                if (keyInfo.Key == ConsoleKey.Backspace)
                {
                    if (sb.Length > 0)
                    {
                        sb.Remove(sb.Length - 1, 1);
                        Console.Write("\b \b");
                    }
                }
                else if (!char.IsControl(keyInfo.KeyChar))
                {
                    sb.Append(keyInfo.KeyChar);
                    Console.Write("*");
                }
            }
            return sb.ToString();
        }

        static string Truncate(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }
            if (text.Length <= maxLength)
            {
                return text;
            }
            return text.Substring(0, maxLength - 2) + "..";
        }
    }
}