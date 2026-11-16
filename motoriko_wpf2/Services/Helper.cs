using motoriko_wpf2.Models;

namespace motoriko_wpf2.Services
{
    public class Helper
    {
        private static AvtobazaDBEntities _context;

        public static AvtobazaDBEntities GetContext()
        {
            if (_context == null)
            {
                _context = new AvtobazaDBEntities();
            }
            return _context;
        }
    }
}