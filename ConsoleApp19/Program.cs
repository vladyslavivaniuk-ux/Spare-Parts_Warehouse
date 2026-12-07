using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace SparePartsWarehouse
{
    class Program
    {
        const int CatCapacity = 20;
        static int[] catIds = new int[CatCapacity];
        static string[] catNames = new string[CatCapacity];
        static bool[] catActive = new bool[CatCapacity];
        static int catCount = 0;
        static int nextCatId = 1;

        const int UserCapacity = 30;
        static int[] userIds = new int[UserCapacity];
        static string[] logins = new string[UserCapacity];
        static int[] hashes = new int[UserCapacity];
        static string[] fullNames = new string[UserCapacity];
        static string[] roles = new string[UserCapacity];
        static bool[] userActive = new bool[UserCapacity];
        static int userCount = 0;
        static int nextUserId = 1;
        static int currentUserIndex = -1;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            const int Capacity = 100;
            int[] ids = new int[Capacity];
            string[] articles = new string[Capacity];
            string[] names = new string[Capacity];
            int[] categoryIds = new int[Capacity];
            int[] quantities = new int[Capacity];
            string[] minStocks = new string[Capacity];
            double[] prices = new double[Capacity];
            string[] shelves = new string[Capacity];

            int count = 0;
            int nextId = 1;

            Console.WriteLine("Папка файлів даних: {0}", PathTo(""));

            LoadAllData(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, ref count, ref nextId, Capacity);

            if (!RunAuthScreen())
            {
                Console.WriteLine("Роботу завершено.");
                return;
            }

            bool isRunning = true;
            while (isRunning)
            {
                Console.WriteLine();
                Console.WriteLine("=== СКЛАД ЗАПЧАСТИН ({0} | {1}) ===", fullNames[currentUserIndex], roles[currentUserIndex]);
                Console.WriteLine("1 — Показати всі записи");
                Console.WriteLine("3 — Пошук запчастин");
                Console.WriteLine("6 — Зведена таблиця (категорії / полиці)");
                if (IsAdmin())
                {
                    Console.WriteLine("2 — Додати запис");
                    Console.WriteLine("4 — Редагувати запис");
                    Console.WriteLine("5 — Видалити запис");
                    Console.WriteLine("7 — Сортування");
                    Console.WriteLine("8 — Зберегти усі дані у файли");
                    Console.WriteLine("9 — Завантажити усі дані з файлів");
                    Console.WriteLine("10 — Заповнити тестовими даними");
                    Console.WriteLine("11 — Довідник категорій");
                }
                Console.WriteLine("12 — Дослід із кодами символів та UTF-8");
                Console.WriteLine("13 — Змінити пароль");
                Console.WriteLine("14 — Вийти з облікового запису");
                Console.WriteLine("0 — Вихід із програми");

                int choice = ReadInt("Оберіть пункт меню: ", 0, 14);
                Console.WriteLine();

                switch (choice)
                {
                    case 1:
                        PrintAllParts(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, count);
                        break;
                    case 2:
                        AddPart(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, ref count, ref nextId, Capacity);
                        break;
                    case 3:
                        SearchParts(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, count);
                        break;
                    case 4:
                        UpdatePart(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, count);
                        break;
                    case 5:
                        DeletePart(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, ref count);
                        break;
                    case 6:
                        ShowPivotReport(categoryIds, quantities, shelves, count);
                        break;
                    case 7:
                        if (RequireAdmin())
                        {
                            Console.WriteLine("Поки не зроблено.");
                        }
                        break;
                    case 8:
                        if (RequireAdmin())
                        {
                            SaveAllData(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, count);
                        }
                        break;
                    case 9:
                        if (RequireAdmin())
                        {
                            string currentLogin = logins[currentUserIndex];
                            LoadAllData(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, ref count, ref nextId, Capacity);
                            RestoreCurrentUserIndex(currentLogin);
                        }
                        break;
                    case 10:
                        SeedTestData(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, ref count, ref nextId, Capacity);
                        break;
                    case 11:
                        ManageCategories();
                        break;
                    case 12:
                        ExploreCharacterCodes();
                        break;
                    case 13:
                        ChangePassword();
                        break;
                    case 14:
                        Console.WriteLine("Ви вийшли з облікового запису {0}.", logins[currentUserIndex]);
                        if (!RunAuthScreen())
                        {
                            isRunning = false;
                            Console.WriteLine("Роботу завершено.");
                        }
                        break;
                    case 0:
                        isRunning = false;
                        Console.WriteLine("Роботу завершено.");
                        break;
                }
            }
        }

        static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);
        }

        static void RestoreCurrentUserIndex(string login)
        {
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].Equals(login, StringComparison.OrdinalIgnoreCase) && userActive[i])
                {
                    currentUserIndex = i;
                    return;
                }
            }
            if (userCount > 0)
            {
                currentUserIndex = 0;
            }
        }

        static void SaveCategories()
        {
            string path = PathTo("categories.txt");
            string[] lines = new string[catCount];
            for (int i = 0; i < catCount; i++)
            {
                lines[i] = catIds[i] + ";" + catNames[i] + ";" + (catActive[i] ? "1" : "0");
            }
            File.WriteAllLines(path, lines, Encoding.UTF8);
        }

        static void LoadCategories()
        {
            string path = PathTo("categories.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл категорій categories.txt не знайдено, створено базовий довідник.");
                catCount = 0;
                nextCatId = 1;
                InitDefaultCategories();
                return;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            catCount = 0;
            int maxId = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                if (catCount == CatCapacity)
                {
                    break;
                }

                string[] parts = lines[i].Split(';');
                if (parts.Length != 3)
                {
                    continue;
                }

                int id;
                if (!int.TryParse(parts[0].Trim(), out id))
                {
                    continue;
                }

                string name = Normalize(parts[1]);
                if (name.Length == 0)
                {
                    continue;
                }

                bool active = parts[2].Trim() == "1";
                catIds[catCount] = id;
                catNames[catCount] = name;
                catActive[catCount] = active;
                catCount++;

                if (id > maxId)
                {
                    maxId = id;
                }
            }

            nextCatId = maxId + 1;
            Console.WriteLine("Завантажено категорій: {0}.", catCount);
        }

        static void SaveUsers()
        {
            string path = PathTo("users.txt");
            string[] lines = new string[userCount];
            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";"
                    + logins[i] + ";"
                    + hashes[i] + ";"
                    + fullNames[i] + ";"
                    + roles[i] + ";"
                    + (userActive[i] ? "1" : "0");
            }
            File.WriteAllLines(path, lines, Encoding.UTF8);
        }

        static void LoadUsers()
        {
            string path = PathTo("users.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл користувачів users.txt не знайдено, створено адміністратора за замовчуванням.");
                userCount = 0;
                nextUserId = 1;
                EnsureDefaultAdmin();
                return;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            userCount = 0;
            int maxId = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                if (userCount == UserCapacity)
                {
                    break;
                }

                string[] parts = lines[i].Split(';');
                if (parts.Length != 6)
                {
                    continue;
                }

                int id;
                int hash;
                if (!int.TryParse(parts[0].Trim(), out id)) continue;
                if (!int.TryParse(parts[2].Trim(), out hash)) continue;

                string login = Normalize(parts[1]).ToLower();
                string fullName = Normalize(parts[3]);
                string role = Normalize(parts[4]);
                if (login.Length == 0 || fullName.Length == 0 || role.Length == 0)
                {
                    continue;
                }

                bool active = parts[5].Trim() == "1";
                userIds[userCount] = id;
                logins[userCount] = login;
                hashes[userCount] = hash;
                fullNames[userCount] = fullName;
                roles[userCount] = role;
                userActive[userCount] = active;
                userCount++;

                if (id > maxId)
                {
                    maxId = id;
                }
            }

            nextUserId = maxId + 1;
            if (userCount == 0)
            {
                EnsureDefaultAdmin();
            }
            else
            {
                Console.WriteLine("Завантажено користувачів: {0}.", userCount);
            }
        }

        static void SaveRecords(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            int count)
        {
            string path = PathTo("records.txt");
            string[] lines = new string[count];
            for (int i = 0; i < count; i++)
            {
                lines[i] = ids[i] + ";"
                    + articles[i] + ";"
                    + names[i] + ";"
                    + categoryIds[i] + ";"
                    + quantities[i] + ";"
                    + minStocks[i] + ";"
                    + prices[i].ToString(CultureInfo.InvariantCulture) + ";"
                    + shelves[i];
            }
            File.WriteAllLines(path, lines, Encoding.UTF8);
        }

        static void LoadRecords(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            ref int count, ref int nextId, int capacity)
        {
            string path = PathTo("records.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл записів records.txt не знайдено, починаємо з порожнього сховища.");
                count = 0;
                nextId = 1;
                return;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            count = 0;
            int maxId = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                if (count == capacity)
                {
                    Console.WriteLine("Досягнуто межі сховища ({0}), решту рядків пропущено.", capacity);
                    break;
                }

                string[] parts = lines[i].Split(';');
                if (parts.Length != 8)
                {
                    continue;
                }

                int id;
                int catId;
                int qty;
                int minStock;
                double price;

                if (!int.TryParse(parts[0].Trim(), out id)) continue;
                if (!int.TryParse(parts[3].Trim(), out catId)) continue;
                if (!int.TryParse(parts[4].Trim(), out qty)) continue;
                if (!int.TryParse(parts[5].Trim(), out minStock)) continue;
                if (!double.TryParse(parts[6].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out price)) continue;

                string article = Normalize(parts[1]);
                string name = Normalize(parts[2]);
                string shelf = Normalize(parts[7]);

                if (article.Length == 0 || name.Length == 0 || shelf.Length == 0)
                {
                    continue;
                }

                ids[count] = id;
                articles[count] = article;
                names[count] = name;
                categoryIds[count] = catId;
                quantities[count] = qty;
                minStocks[count] = minStock.ToString();
                prices[count] = price;
                shelves[count] = shelf;

                count++;
                if (id > maxId)
                {
                    maxId = id;
                }
            }

            nextId = maxId + 1;
            Console.WriteLine("Завантажено записів запчастин: {0}.", count);
        }

        static void SaveAllData(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            int count)
        {
            try
            {
                SaveCategories();
                SaveUsers();
                SaveRecords(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, count);
                Console.WriteLine(
                    "Усі дані збережено (категорій: {0}, користувачів: {1}, запчастин: {2}).",
                    catCount, userCount, count);
            }
            catch (IOException e)
            {
                Console.WriteLine("Помилка під час збереження файлів: {0}", e.Message);
            }
        }

        static void LoadAllData(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            ref int count, ref int nextId, int capacity)
        {
            try
            {
                LoadCategories();
                LoadUsers();
                LoadRecords(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, ref count, ref nextId, capacity);
            }
            catch (IOException e)
            {
                Console.WriteLine("Помилка під час читання файлів: {0}", e.Message);
            }
        }

        static int PasswordHash(string password)
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];
            }
            return hash;
        }

        static void EnsureDefaultAdmin()
        {
            if (userCount > 0)
            {
                return;
            }

            userIds[userCount] = nextUserId;
            logins[userCount] = "admin";
            hashes[userCount] = PasswordHash("admin123");
            fullNames[userCount] = "Головний адміністратор";
            roles[userCount] = "адміністратор";
            userActive[userCount] = true;
            userCount++;
            nextUserId++;
        }

        static bool IsAdmin()
        {
            return currentUserIndex >= 0 && roles[currentUserIndex] == "адміністратор";
        }

        static bool RequireAdmin()
        {
            if (!IsAdmin())
            {
                Console.WriteLine("Відмовлено в доступі: ця дія доступна лише адміністратору.");
                return false;
            }
            return true;
        }

        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b");
                    }
                    continue;
                }
                if (!char.IsControl(key.KeyChar))
                {
                    password += key.KeyChar;
                    Console.Write("*");
                }
            }
        }

        static bool Register()
        {
            if (userCount >= UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }

            Console.WriteLine("--- Реєстрація нового користувача ---");
            string login = ReadCodeOrShelf("Логін (3 - 20 символів, латиниця/цифри/дефіс): ", 3, 20).ToLower();
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].Equals(login, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Такий логін уже зайнятий.");
                    return false;
                }
            }

            string password = ReadPassword("Пароль (мін. 4 символи): ");
            if (password.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return false;
            }

            string fullName = ReadValidatedName("Прізвище та ім'я: ", true, 2, 40);

            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = PasswordHash(password);
            fullNames[userCount] = fullName;
            roles[userCount] = "користувач";
            userActive[userCount] = true;
            userCount++;
            nextUserId++;

            try
            {
                SaveUsers();
            }
            catch (IOException)
            {
            }

            Console.WriteLine("Користувача «{0}» створено. Тепер увійдіть у систему.", login);
            return true;
        }

        static int Login()
        {
            Console.WriteLine("--- Вхід у систему ---");
            string login = ReadText("Логін: ", 1, 20);
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);

            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].Equals(login, StringComparison.OrdinalIgnoreCase)
                    && hashes[i] == hash
                    && userActive[i])
                {
                    return i;
                }
            }

            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        static bool RunAuthScreen()
        {
            currentUserIndex = -1;
            while (currentUserIndex == -1)
            {
                Console.WriteLine();
                Console.WriteLine("=== АВТОРИЗАЦІЯ: СКЛАД ЗАПЧАСТИН ===");
                Console.WriteLine("1 — Увійти");
                Console.WriteLine("2 — Зареєструватися");
                Console.WriteLine("0 — Вихід із програми");

                int action = ReadInt("Оберіть дію (0 - 2): ", 0, 2);
                Console.WriteLine();

                if (action == 1)
                {
                    int idx = Login();
                    if (idx >= 0)
                    {
                        currentUserIndex = idx;
                        Console.WriteLine("Вітаємо, {0} ({1})!", fullNames[idx], roles[idx]);
                        return true;
                    }
                }
                else if (action == 2)
                {
                    Register();
                }
                else
                {
                    return false;
                }
            }
            return true;
        }

        static void ChangePassword()
        {
            if (currentUserIndex < 0)
            {
                return;
            }

            Console.WriteLine("--- Зміна пароля ---");
            string oldPassword = ReadPassword("Введіть поточний пароль: ");
            if (PasswordHash(oldPassword) != hashes[currentUserIndex])
            {
                Console.WriteLine("Помилка: поточний пароль неправильний.");
                return;
            }

            string newPassword1 = ReadPassword("Введіть новий пароль (мін. 4 символи): ");
            if (newPassword1.Length < 4)
            {
                Console.WriteLine("Помилка: новий пароль закороткий.");
                return;
            }

            string newPassword2 = ReadPassword("Повторіть новий пароль: ");
            if (newPassword1 != newPassword2)
            {
                Console.WriteLine("Помилка: введені паролі не збігаються.");
                return;
            }

            hashes[currentUserIndex] = PasswordHash(newPassword1);
            try
            {
                SaveUsers();
            }
            catch (IOException)
            {
            }
            Console.WriteLine("Пароль успішно змінено.");
        }

        static void ExploreCharacterCodes()
        {
            Console.WriteLine("--- Дослід із кодами символів та UTF-8 ---");
            Console.Write("Введіть рядок для аналізу: ");
            string text = Console.ReadLine();
            if (text == null)
            {
                text = "";
            }

            int totalBytes = Encoding.UTF8.GetByteCount(text);

            Console.WriteLine();
            Console.WriteLine("{0,4} | {1,-8} | {2,10} | {3,12}", "Поз.", "Символ", "Код (Dec)", "Байтів UTF-8");
            Console.WriteLine(new string('-', 44));

            int i = 0;
            while (i < text.Length)
            {
                string piece;
                int codePoint;
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    piece = text.Substring(i, 2);
                    codePoint = char.ConvertToUtf32(text[i], text[i + 1]);
                    i += 2;
                }
                else
                {
                    piece = text.Substring(i, 1);
                    codePoint = (int)text[i];
                    i++;
                }

                int bytes = Encoding.UTF8.GetByteCount(piece);
                string displaySymbol = piece == " " ? "[пробіл]" : piece;
                Console.WriteLine("{0,4} | {1,-8} | {2,10} | {3,12}", i, displaySymbol, codePoint, bytes);
            }

            Console.WriteLine(new string('-', 44));
            Console.WriteLine("Кількість символів (Length): {0}", text.Length);
            Console.WriteLine("Розмір у байтах (UTF-8): {0}", totalBytes);
        }

        static string Normalize(string input)
        {
            if (input == null)
            {
                return "";
            }
            string result = input.Trim();
            while (result.Contains("  "))
            {
                result = result.Replace("  ", " ");
            }
            return result;
        }

        static string Fit(string value, int width)
        {
            if (value == null)
            {
                value = "";
            }
            if (value.Length <= width)
            {
                return value.PadRight(width);
            }
            if (width <= 1)
            {
                return value.Substring(0, width);
            }
            return value.Substring(0, width - 1) + "\u2026";
        }

        static bool IsValidLettersOnlyName(string value)
        {
            if (value.Length < 2)
            {
                return false;
            }
            int letterCount = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetter(c))
                {
                    letterCount++;
                }
                else if (c != ' ' && c != '-' && c != '\'' && c != '\u2019')
                {
                    return false;
                }
            }
            return letterCount >= 2;
        }

        static bool IsValidPartName(string value)
        {
            if (value.Length < 2)
            {
                return false;
            }
            int letterCount = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetter(c))
                {
                    letterCount++;
                }
                else if (!char.IsDigit(c) && c != ' ' && c != '-' && c != '\'' && c != '\u2019' && c != '.')
                {
                    return false;
                }
            }
            return letterCount >= 2;
        }

        static bool IsValidCodeOrShelf(string value)
        {
            if (value.Length < 1)
            {
                return false;
            }
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!char.IsLetterOrDigit(c) && c != '-')
                {
                    return false;
                }
            }
            return true;
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Normalize(Console.ReadLine());
                int value;
                if (int.TryParse(input, out value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine("Помилка: введіть ціле число від {0} до {1}.", min, max);
            }
        }

        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Normalize(Console.ReadLine()).Replace('.', ',');
                double value;
                if (double.TryParse(input, out value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine("Помилка: введіть число від {0} до {1}.", min, max);
            }
        }

        static string ReadText(string prompt, int minLength, int maxLength)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Normalize(Console.ReadLine());
                if (value.Length < minLength)
                {
                    Console.WriteLine("Помилка: потрібно щонайменше {0} символи.", minLength);
                    continue;
                }
                if (value.Length > maxLength)
                {
                    Console.WriteLine("Помилка: не більше {0} символів.", maxLength);
                    continue;
                }
                return value;
            }
        }

        static string ReadValidatedName(string prompt, bool strictLettersOnly, int minLength, int maxLength)
        {
            while (true)
            {
                string value = ReadText(prompt, minLength, maxLength);
                bool ok = strictLettersOnly ? IsValidLettersOnlyName(value) : IsValidPartName(value);
                if (ok)
                {
                    return value;
                }
                if (strictLettersOnly)
                {
                    Console.WriteLine("Помилка: назва має містити лише літери, пробіли, дефіси чи апострофи (мін. 2 літери, без цифр і спецсимволів).");
                }
                else
                {
                    Console.WriteLine("Помилка: найменування має містити щонайменше 2 літери і не містити службових символів.");
                }
            }
        }

        static string ReadCodeOrShelf(string prompt, int minLength, int maxLength)
        {
            while (true)
            {
                string value = ReadText(prompt, minLength, maxLength).ToUpper();
                if (IsValidCodeOrShelf(value))
                {
                    return value;
                }
                Console.WriteLine("Помилка: дозволені лише літери, цифри та дефіс без пробілів.");
            }
        }

        static void InitDefaultCategories()
        {
            string[] defaults = { "Двигун", "Гальмівна система", "Електрика", "Мастила та рідини", "Підвіска" };
            for (int i = 0; i < defaults.Length; i++)
            {
                catIds[catCount] = nextCatId;
                catNames[catCount] = defaults[i];
                catActive[catCount] = true;
                catCount++;
                nextCatId++;
            }
        }

        static int CategoryIndex(int id)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id)
                {
                    return i;
                }
            }
            return -1;
        }

        static string CategoryName(int id)
        {
            int idx = CategoryIndex(id);
            if (idx >= 0)
            {
                return catNames[idx];
            }
            return "(невідома)";
        }

        static void PrintCategories(bool onlyActive)
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник категорій порожній.");
                return;
            }

            int shown = 0;
            Console.WriteLine("{0,4} | {1} | {2}", "Код", Fit("Назва категорії", 24), Fit("Стан", 10));
            Console.WriteLine(new string('-', 44));
            for (int i = 0; i < catCount; i++)
            {
                if (onlyActive && !catActive[i])
                {
                    continue;
                }
                string status = catActive[i] ? "Активна" : "Вимкнена";
                Console.WriteLine("{0,4} | {1} | {2}", catIds[i], Fit(catNames[i], 24), Fit(status, 10));
                shown++;
            }

            if (shown == 0)
            {
                Console.WriteLine("Немає активних категорій.");
            }
        }

        static void AddCategory()
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (catCount >= CatCapacity)
            {
                Console.WriteLine("Довідник категорій заповнений.");
                return;
            }

            string name = ReadValidatedName("Введіть назву нової категорії: ", true, 2, 40);
            for (int i = 0; i < catCount; i++)
            {
                if (catNames[i].Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Така категорія вже є.");
                    return;
                }
            }

            catIds[catCount] = nextCatId;
            catNames[catCount] = name;
            catActive[catCount] = true;
            catCount++;
            nextCatId++;
            Console.WriteLine("Категорію «{0}» додано з кодом {1}.", name, catIds[catCount - 1]);
        }

        static void DeactivateCategory()
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (catCount == 0)
            {
                Console.WriteLine("Довідник категорій порожній.");
                return;
            }

            PrintCategories(false);
            int targetId = ReadInt("Введіть код категорії для вимкнення: ", 1, int.MaxValue);
            int idx = CategoryIndex(targetId);

            if (idx == -1)
            {
                Console.WriteLine("Категорію з кодом {0} не знайдено.", targetId);
                return;
            }

            if (!catActive[idx])
            {
                Console.WriteLine("Ця категорія вже вимкнена.");
                return;
            }

            catActive[idx] = false;
            Console.WriteLine("Категорію «{0}» вимкнено.", catNames[idx]);
        }

        static void ManageCategories()
        {
            if (!RequireAdmin())
            {
                return;
            }

            bool inMenu = true;
            while (inMenu)
            {
                Console.WriteLine();
                Console.WriteLine("--- Довідник категорій ---");
                Console.WriteLine("1 — Показати всі категорії");
                Console.WriteLine("2 — Додати категорію");
                Console.WriteLine("3 — Вимкнути категорію");
                Console.WriteLine("0 — Повернутися до головного меню");

                int cmd = ReadInt("Оберіть дію (0 - 3): ", 0, 3);
                Console.WriteLine();

                switch (cmd)
                {
                    case 1:
                        PrintCategories(false);
                        break;
                    case 2:
                        AddCategory();
                        break;
                    case 3:
                        DeactivateCategory();
                        break;
                    case 0:
                        inMenu = false;
                        break;
                }
            }
        }

        static int SelectActiveCategory()
        {
            bool hasActive = false;
            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i])
                {
                    hasActive = true;
                    break;
                }
            }

            if (!hasActive)
            {
                return -1;
            }

            Console.WriteLine("Доступні категорії:");
            PrintCategories(true);

            while (true)
            {
                int code = ReadInt("Оберіть код категорії: ", 1, int.MaxValue);
                int idx = CategoryIndex(code);
                if (idx >= 0 && catActive[idx])
                {
                    return code;
                }
                Console.WriteLine("Помилка: категорії з таким кодом не існує або вона вимкнена.");
            }
        }

        static void AddPart(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            ref int count, ref int nextId, int capacity)
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (count >= capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            Console.WriteLine("--- Додавання нової деталі ---");
            int categoryId = SelectActiveCategory();
            if (categoryId == -1)
            {
                Console.WriteLine("Немає жодної активної категорії. Спочатку додайте категорію у довіднику.");
                return;
            }

            string article = ReadCodeOrShelf("Артикул (наприклад, BRK-001): ", 2, 15);
            string name = ReadValidatedName("Найменування деталі: ", false, 2, 60);
            int quantity = ReadInt("Кількість на складі (0 - 100000): ", 0, 100000);
            int minStockNum = ReadInt("Мінімальний залишок (0 - 100000): ", 0, 100000);
            double price = ReadDouble("Ціна за одиницю (грн, 0,01 - 1000000): ", 0.01, 1000000.0);
            string shelf = ReadCodeOrShelf("Полиця зберігання (наприклад, A-12): ", 1, 10);

            ids[count] = nextId;
            articles[count] = article;
            names[count] = name;
            categoryIds[count] = categoryId;
            quantities[count] = quantity;
            minStocks[count] = minStockNum.ToString();
            prices[count] = price;
            shelves[count] = shelf;

            count++;
            nextId++;

            Console.WriteLine("\nДодано деталь №{0}.", ids[count - 1]);
        }

        static int CountLowStockParts(int[] quantities, string[] minStocks, int count)
        {
            if (count == 0)
            {
                return 0;
            }

            int lowStockCount = 0;
            for (int i = 0; i < count; i++)
            {
                int minStockValue;
                if (int.TryParse(minStocks[i], out minStockValue))
                {
                    if (quantities[i] < minStockValue)
                    {
                        lowStockCount++;
                    }
                }
            }
            return lowStockCount;
        }

        static void PrintPartHeader()
        {
            Console.WriteLine(
                "{0,4} | {1} | {2} | {3} | {4,9} | {5,10} | {6,11} | {7}",
                "№", Fit("Артикул", 10), Fit("Найменування", 22), Fit("Категорія", 18),
                "Кількість", "Мін. зал.", "Ціна (грн)", Fit("Полиця", 7));
            Console.WriteLine(new string('-', 114));
        }

        static void PrintPartRow(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            int index)
        {
            Console.WriteLine(
                "{0,4} | {1} | {2} | {3} | {4,9} | {5,10} | {6,11:F2} | {7}",
                ids[index],
                Fit(articles[index], 10),
                Fit(names[index], 22),
                Fit(CategoryName(categoryIds[index]), 18),
                quantities[index],
                minStocks[index],
                prices[index],
                Fit(shelves[index], 7));
        }

        static void PrintAllParts(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            PrintPartHeader();
            for (int i = 0; i < count; i++)
            {
                PrintPartRow(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, i);
            }

            int lowStock = CountLowStockParts(quantities, minStocks, count);
            Console.WriteLine("\nЗаписів: {0}. Позицій, яких менше за мінімальний залишок: {1}.", count, lowStock);
        }

        static int FindIndexById(int[] ids, int count, int targetId)
        {
            for (int i = 0; i < count; i++)
            {
                if (ids[i] == targetId)
                {
                    return i;
                }
            }
            return -1;
        }

        static bool MatchesText(string source, string query, bool startsWithOnly)
        {
            if (source == null)
            {
                return false;
            }
            if (startsWithOnly)
            {
                return source.StartsWith(query, StringComparison.OrdinalIgnoreCase);
            }
            return source.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static void SearchParts(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Список порожній. Немає чого шукати.");
                return;
            }

            Console.WriteLine("--- Пошук запчастин ---");
            Console.WriteLine("1 — пошук за кодом категорії");
            Console.WriteLine("2 — текстовий пошук по всіх полях (артикул, найменування, категорія, полиця)");
            int mode = ReadInt("Оберіть тип пошуку (1 - 2): ", 1, 2);

            int foundCount = 0;

            if (mode == 1)
            {
                PrintCategories(false);
                int targetCat = ReadInt("Введіть код категорії: ", 1, int.MaxValue);
                Console.WriteLine();
                PrintPartHeader();
                for (int i = 0; i < count; i++)
                {
                    if (categoryIds[i] == targetCat)
                    {
                        PrintPartRow(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, i);
                        foundCount++;
                    }
                }
            }
            else
            {
                Console.WriteLine("Режим зіставлення:");
                Console.WriteLine("1 — шукати будь-де в рядку");
                Console.WriteLine("2 — шукати тільки з початку значення");
                int matchMode = ReadInt("Оберіть режим (1 - 2): ", 1, 2);
                bool startsWithOnly = matchMode == 2;

                Console.Write("Введіть пошуковий запит: ");
                string query = Normalize(Console.ReadLine());
                if (query.Length == 0)
                {
                    Console.WriteLine("Пошуковий запит порожній. Нічого шукати.");
                    return;
                }

                Console.WriteLine();
                Console.WriteLine(
                    "{0,4} | {1} | {2} | {3} | {4,9} | {5,10} | {6,11} | {7} | {8}",
                    "№", Fit("Артикул", 10), Fit("Найменування", 22), Fit("Категорія", 18),
                    "Кількість", "Мін. зал.", "Ціна (грн)", Fit("Полиця", 7), "Збіг у полях");
                Console.WriteLine(new string('-', 145));

                for (int i = 0; i < count; i++)
                {
                    string catName = CategoryName(categoryIds[i]);
                    string matchedFields = "";

                    if (MatchesText(articles[i], query, startsWithOnly))
                    {
                        matchedFields = AppendFieldLabel(matchedFields, "Артикул");
                    }
                    if (MatchesText(names[i], query, startsWithOnly))
                    {
                        matchedFields = AppendFieldLabel(matchedFields, "Найменування");
                    }
                    if (MatchesText(catName, query, startsWithOnly))
                    {
                        matchedFields = AppendFieldLabel(matchedFields, "Категорія");
                    }
                    if (MatchesText(shelves[i], query, startsWithOnly))
                    {
                        matchedFields = AppendFieldLabel(matchedFields, "Полиця");
                    }

                    if (matchedFields.Length > 0)
                    {
                        Console.WriteLine(
                            "{0,4} | {1} | {2} | {3} | {4,9} | {5,10} | {6,11:F2} | {7} | {8}",
                            ids[i],
                            Fit(articles[i], 10),
                            Fit(names[i], 22),
                            Fit(catName, 18),
                            quantities[i],
                            minStocks[i],
                            prices[i],
                            Fit(shelves[i], 7),
                            matchedFields);
                        foundCount++;
                    }
                }
            }

            if (foundCount == 0)
            {
                Console.WriteLine("За вашим запитом записів не знайдено.");
            }
            else
            {
                Console.WriteLine("\nЗнайдено записів: {0}.", foundCount);
            }
        }

        static string AppendFieldLabel(string current, string fieldName)
        {
            if (current.Length == 0)
            {
                return fieldName;
            }
            return current + ", " + fieldName;
        }

        static void UpdatePart(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            int count)
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Список порожній. Немає чого змінювати.");
                return;
            }

            PrintAllParts(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, count);
            Console.WriteLine();

            int targetId = ReadInt("Введіть № деталі для редагування: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, targetId);

            if (index == -1)
            {
                Console.WriteLine("Запис з №{0} не знайдено.", targetId);
                return;
            }

            Console.WriteLine("\nОбраний запис:");
            PrintPartHeader();
            PrintPartRow(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, index);

            Console.WriteLine("\nЩо саме змінити?");
            Console.WriteLine("1 — кількість на складі");
            Console.WriteLine("2 — ціну");
            Console.WriteLine("3 — мінімальний залишок");
            Console.WriteLine("4 — полицю зберігання");
            Console.WriteLine("5 — найменування");
            Console.WriteLine("0 — скасувати");

            int fieldChoice = ReadInt("Ваш вибір: ", 0, 5);
            switch (fieldChoice)
            {
                case 1:
                    quantities[index] = ReadInt("Нова кількість на складі (0 - 100000): ", 0, 100000);
                    Console.WriteLine("Кількість оновлено.");
                    break;
                case 2:
                    prices[index] = ReadDouble("Нова ціна (грн, 0,01 - 1000000): ", 0.01, 1000000.0);
                    Console.WriteLine("Ціну оновлено.");
                    break;
                case 3:
                    int newMin = ReadInt("Новий мінімальний залишок (0 - 100000): ", 0, 100000);
                    minStocks[index] = newMin.ToString();
                    Console.WriteLine("Мінімальний залишок оновлено.");
                    break;
                case 4:
                    shelves[index] = ReadCodeOrShelf("Нова полиця зберігання: ", 1, 10);
                    Console.WriteLine("Полицю оновлено.");
                    break;
                case 5:
                    names[index] = ReadValidatedName("Нове найменування: ", false, 2, 60);
                    Console.WriteLine("Найменування оновлено.");
                    break;
                case 0:
                    Console.WriteLine("Редагування скасовано.");
                    break;
            }
        }

        static void DeletePart(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            ref int count)
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Список порожній. Немає чого видаляти.");
                return;
            }

            PrintAllParts(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, count);
            Console.WriteLine();

            int targetId = ReadInt("Введіть № деталі для видалення: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, targetId);

            if (index == -1)
            {
                Console.WriteLine("Запис з №{0} не знайдено.", targetId);
                return;
            }

            Console.WriteLine("\nВи збираєтесь видалити запис:");
            PrintPartHeader();
            PrintPartRow(ids, articles, names, categoryIds, quantities, minStocks, prices, shelves, index);

            Console.Write("\nПідтвердити видалення? (1 — так, 0 — ні): ");
            string confirm = Normalize(Console.ReadLine());
            if (confirm != "1")
            {
                Console.WriteLine("Видалення скасовано.");
                return;
            }

            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                articles[i] = articles[i + 1];
                names[i] = names[i + 1];
                categoryIds[i] = categoryIds[i + 1];
                quantities[i] = quantities[i + 1];
                minStocks[i] = minStocks[i + 1];
                prices[i] = prices[i + 1];
                shelves[i] = shelves[i + 1];
            }

            count--;
            Console.WriteLine("Запис №{0} видалено.", targetId);
        }

        static void SeedTestData(
            int[] ids, string[] articles, string[] names, int[] categoryIds,
            int[] quantities, string[] minStocks, double[] prices, string[] shelves,
            ref int count, ref int nextId, int capacity)
        {
            if (!RequireAdmin())
            {
                return;
            }

            string[] demoArticles = { "FLT-102", "BRK-405", "SPK-019", "BLT-880", "OIL-530", "SHK-214" };
            string[] demoNames = { "Фільтр масляний", "Колодки гальмівні", "Свічка запалювання", "Ремінь ГРМ", "Олива синтетична 5W-30", "Амортизатор передній" };
            int[] demoCats = { 1, 2, 3, 1, 4, 5 };
            int[] demoQuantities = { 4, 15, 3, 12, 6, 2 };
            string[] demoMinStocks = { "10", "8", "12", "5", "10", "4" };
            double[] demoPrices = { 320.00, 1450.50, 210.00, 980.00, 1650.00, 2890.00 };
            string[] demoShelves = { "A-01", "B-04", "A-01", "C-11", "D-02", "B-04" };

            int added = 0;
            for (int i = 0; i < demoArticles.Length; i++)
            {
                if (count >= capacity)
                {
                    Console.WriteLine("Сховище заповнене. Додано лише {0} тестових записів.", added);
                    return;
                }

                ids[count] = nextId;
                articles[count] = demoArticles[i];
                names[count] = demoNames[i];
                categoryIds[count] = demoCats[i];
                quantities[count] = demoQuantities[i];
                minStocks[count] = demoMinStocks[i];
                prices[count] = demoPrices[i];
                shelves[count] = demoShelves[i];

                count++;
                nextId++;
                added++;
            }
            Console.WriteLine("Додано {0} тестових записів про запчастини.", added);
        }

        static int CollectUniqueShelves(string[] shelves, int count, string[] uniqueShelves)
        {
            int shelfCount = 0;
            for (int i = 0; i < count; i++)
            {
                string current = shelves[i].Trim().ToUpper();
                bool exists = false;
                for (int j = 0; j < shelfCount; j++)
                {
                    if (uniqueShelves[j] == current)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    uniqueShelves[shelfCount] = current;
                    shelfCount++;
                }
            }
            return shelfCount;
        }

        static int FindShelfIndex(string[] uniqueShelves, int shelfCount, string shelf)
        {
            string normalized = shelf.Trim().ToUpper();
            for (int j = 0; j < shelfCount; j++)
            {
                if (uniqueShelves[j] == normalized)
                {
                    return j;
                }
            }
            return -1;
        }

        static int[,] BuildPivotGrid(
            int[] categoryIds, int[] quantities, string[] shelves,
            int count, string[] uniqueShelves, int shelfCount, int mode)
        {
            int[,] grid = new int[catCount, shelfCount];
            for (int k = 0; k < count; k++)
            {
                int row = CategoryIndex(categoryIds[k]);
                int col = FindShelfIndex(uniqueShelves, shelfCount, shelves[k]);
                if (row >= 0 && col >= 0)
                {
                    if (mode == 1)
                    {
                        grid[row, col]++;
                    }
                    else
                    {
                        grid[row, col] += quantities[k];
                    }
                }
            }
            return grid;
        }

        static void PrintPivotGrid(int[,] grid, string[] uniqueShelves, int mode)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);

            string title = mode == 1
                ? "Зведена таблиця: кількість позицій (категорії x полиці)"
                : "Зведена таблиця: сумарний залишок одиниць на складі (категорії x полиці)";
            Console.WriteLine(title);

            Console.Write("{0} |", Fit("Категорія \\ Полиця", 20));
            for (int j = 0; j < cols; j++)
            {
                Console.Write("{0,8} |", uniqueShelves[j]);
            }
            Console.WriteLine("{0,10}", "Разом");

            int lineLen = 22 + cols * 10 + 10;
            Console.WriteLine(new string('-', lineLen));

            int[] colTotals = new int[cols];
            int grandTotalByRows = 0;

            for (int i = 0; i < rows; i++)
            {
                int rowTotal = 0;
                Console.Write("{0} |", Fit(catNames[i], 20));
                for (int j = 0; j < cols; j++)
                {
                    int val = grid[i, j];
                    Console.Write("{0,8} |", val);
                    rowTotal += val;
                    colTotals[j] += val;
                }
                Console.WriteLine("{0,10}", rowTotal);
                grandTotalByRows += rowTotal;
            }

            Console.WriteLine(new string('-', lineLen));
            Console.Write("{0} |", Fit("Разом по полицях", 20));
            int grandTotalByCols = 0;
            for (int j = 0; j < cols; j++)
            {
                Console.Write("{0,8} |", colTotals[j]);
                grandTotalByCols += colTotals[j];
            }
            Console.WriteLine("{0,10}", grandTotalByRows);

            Console.WriteLine(
                "\nПеревірка підсумків: сума рядків = {0}, сума стовпців = {1} ({2}).",
                grandTotalByRows,
                grandTotalByCols,
                grandTotalByRows == grandTotalByCols ? "збігаються" : "помилка");
        }

        static void ShowPivotReport(int[] categoryIds, int[] quantities, string[] shelves, int count)
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник категорій порожній. Неможливо побудувати таблицю.");
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Сховище записів порожнє. Немає даних для зведеної таблиці.");
                return;
            }

            Console.WriteLine("--- Зведена таблиця ---");
            Console.WriteLine("1 — кількість позицій запчастин");
            Console.WriteLine("2 — сума кількості одиниць на складі");
            int mode = ReadInt("Оберіть показник для комірок (1 - 2): ", 1, 2);
            Console.WriteLine();

            string[] uniqueShelves = new string[count];
            int shelfCount = CollectUniqueShelves(shelves, count, uniqueShelves);
            int[,] grid = BuildPivotGrid(categoryIds, quantities, shelves, count, uniqueShelves, shelfCount, mode);
            PrintPivotGrid(grid, uniqueShelves, mode);
        }
    }
}