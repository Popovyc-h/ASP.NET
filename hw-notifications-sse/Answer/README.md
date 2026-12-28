## 1. Чому в AppDbContext достатньо двох складених індексів замість чотирьох (включно з окремими індексами на UserId та (UserId, IsRead))

- За правилом лівого префікса B-tree два складені індекси вже покривають вибірки за UserId, (UserId, IsRead) і сортування за датою, тоді як окремі індекси лише роздувають БД та сповільнюють записи.

## 2. У чому різниця між ExecuteUpdateAsync у MarkAllAsRead та FindAsync + SaveChangesAsync у MarkAsRead

- FindAsync + SaveChangesAsync завантажує та трекає один запис для точкових перевірок і 404/ідемпотентності, а ExecuteUpdateAsync виконує миттєвий масовий SQL UPDATE без трекінгу та зайвої пам'яті.

## 3. Що саме бере на себе TypedResults.ServerSentEvents порівняно з ручним записом у HttpContext.Response, і навіщо при цьому все одно потрібен Channel<T> у NotificationBroadcaster?

- TypedResults.ServerSentEvents бере на себе заголовки, форматування SSE-кадрів і серіалізацію потоку, а Channel<T> розв'язує POST-запит і відкрите з'єднання, буферизуючи події між ними.

## 4. Навіщо в NotificationBroadcaster використано обмежений канал (BoundedChannelOptions(100) + DropOldest)?

- Ліміт у 100 елементів захищає пам'ять від повільних клієнтів, а DropOldest не блокує розсилку й зберігає найсвіжіші сповіщення, дозволяючи дочитати пропущене через REST.
