using BlockChain;

var blockChain = new MyBlockChain();

while (true)
{
    Console.WriteLine("\n========== BLOCKCHAIN MENU ==========");
    Console.WriteLine("--- Рівень 1: Створення ланцюга ---");
    Console.WriteLine("1. Додати 5 блоків з подіями");
    Console.WriteLine("2. Додати свій блок");
    Console.WriteLine("3. Вивести весь ланцюг");
    Console.WriteLine("--- Рівень 2: Blockchain Explorer ---");
    Console.WriteLine("4. Пошук блоку за Index");
    Console.WriteLine("5. Пошук подій за текстом у Data");
    Console.WriteLine("--- Рівень 3: Перевірка безпеки ---");
    Console.WriteLine("6. Перевірити блокчейн (IsValid)");
    Console.WriteLine("7. Змінити Data у другому блоці");
    Console.WriteLine("0. Вихід");
    Console.Write("\nОберіть пункт: ");

    switch (Console.ReadLine())
    {
        case "1":
            blockChain.AddBlock("User registered: Alice");
            blockChain.AddBlock("Purchase: Alice bought a laptop for 1200 USD");
            blockChain.AddBlock("Transfer: Alice sent 50 USD to Bob");
            blockChain.AddBlock("User registered: Charlie");
            blockChain.AddBlock("Purchase: Charlie bought headphones for 80 USD");
            Console.WriteLine("Додано 5 блоків.");
            break;

        case "2":
            Console.Write("Введіть Data: ");
            var data = Console.ReadLine() ?? "";
            blockChain.AddBlock(data);
            Console.WriteLine("Блок додано.");
            break;

        case "3":
            blockChain.PrintChain();
            break;

        case "4":
            Console.Write("Введіть Index: ");
            if (int.TryParse(Console.ReadLine(), out int index))
            {
                var block = blockChain.FindByIndex(index);
                if (block == null)
                    Console.WriteLine("Блок не знайдено.");
                else
                    block.Print();
            }
            else
            {
                Console.WriteLine("Некоректне число.");
            }
            break;

        case "5":
            Console.Write("Введіть текст для пошуку: ");
            var query = Console.ReadLine() ?? "";
            var results = blockChain.SearchByData(query);
            Console.WriteLine($"Знайдено блоків: {results.Count}");
            foreach (var b in results)
                b.Print();
            break;

        case "6":
            if (blockChain.IsValid(out int badIndex))
                Console.WriteLine("Blockchain is valid.");
            else
                Console.WriteLine($"Blockchain is CORRUPTED. First invalid block: {badIndex}");
            break;

        case "7":
            if (blockChain.Chain.Count < 2)
            {
                Console.WriteLine("Спочатку додайте блоки (пункт 1).");
                break;
            }
            blockChain.Chain[1].Data = "Purchase: Alice bought a laptop for 1 USD";
            Console.WriteLine("Data у другому блоці змінено. Тепер виконайте пункт 6.");
            break;

        case "0":
            Console.WriteLine("Бувайте!");
            return;

        default:
            Console.WriteLine("Невідомий пункт меню.");
            break;
    }
}