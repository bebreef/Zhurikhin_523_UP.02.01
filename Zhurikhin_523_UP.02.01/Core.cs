namespace Zhurikhin_523_UP._02._01
{
    internal class Core
    {
        public static Entities1 Context = new Entities1();

        /// <summary>
        /// После ошибки открывает контекст заново, чтобы при следующем сохранении
        /// не записать в базу изменения из неудачной попытки.
        /// </summary>
        public static void Reset()
        {
            Context.Dispose();
            Context = new Entities1();
        }
    }
}
