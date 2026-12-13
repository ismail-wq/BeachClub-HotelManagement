using Hotel.Domain.Entities;

namespace Hotel.Infrastructure.Services;

public interface IReservationDocumentService
{
    byte[] CreatePdf(Reservation reservation);
    byte[] CreateExcel(IEnumerable<Reservation> reservations);
    byte[] CreateCsv(IEnumerable<Reservation> reservations);
}
