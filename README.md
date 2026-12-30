# Ch04 — EF Core, PostgreSQL và Full API: EduHub Database (starter)

Bài tập Ch04, đánh giá theo HĐ1.3 (Bài tập chương). Đọc đề bài đầy đủ ở `../de-bai.html` và rubric ở `../rubric.html`.
CLO liên quan: CLO1, CLO2, CLO4 (và CLO5, CLO7 qua quy trình Pull Request và tự nghiên cứu).

Starter đã build được. Mọi chỗ cần bạn viết đều có `// TODO [Nhiệm vụ n]` khớp với đề bài.

## Chạy

```bash
docker compose up -d                       # PostgreSQL 16 (DB_PORT=5433 nếu cổng 5432 đã bị chiếm)
dotnet build
dotnet test                                # test mẫu của Domain chạy ngay; các test Skip là việc của bạn
dotnet ef migrations add Init --project EduHub.Infrastructure --startup-project EduHub.API
dotnet run --project EduHub.API --urls http://localhost:5000     # Swagger: http://localhost:5000/swagger
```

Cài công cụ nếu chưa có: `dotnet tool install --global dotnet-ef`.

## Danh sách TODO theo nhiệm vụ

| Nhiệm vụ | Việc cần làm | Nơi làm |
|---|---|---|
| 1. EF Core, PostgreSQL, migration, seeding (20đ) | `OnModelCreating`, `SeedAsync`, `AddDbContext`, tự động migrate khi khởi động, migration `Init` | `EduHubDbContext.cs`, `Program.cs` |
| 2. Repository và Unit of Work (15đ) | `EfUnitOfWork`, các hàm truy vấn của repository, DI | `Repositories/*.cs` |
| 3. CRUD, DTO, validation, phân trang (25đ) | `SearchAsync` (filter, order, skip/take), `EventService`, `ClubService`, `GetEventsQueryHandler`, validation trong `Requests.cs` | `EduHub.Application`, `Requests.cs` |
| 4. Registration API (15đ) | đăng ký, hủy, danh sách đăng ký, các test Moq | `RegisterForEventCommand.cs`, `RegistrationQueries.cs`, `EfRegistrationRepository.cs`, `EduHub.Tests` |
| 5. Dapper cho báo cáo (10đ) | câu SQL và `QueryAsync` | `DapperEventReportQuery.cs` |
| 6. ProblemDetails và Serilog (15đ) | `GlobalExceptionHandler`, `AddProblemDetails`, cấu hình Serilog, log có cấu trúc | `GlobalExceptionHandler.cs`, `Program.cs`, `appsettings.json` |

## Ghi chú thiết kế

1. **Vì sao dự án này có `IEventRepository` nhưng không tạo `IMemberRepository` hay generic `IRepository<T>`?**
   - Chương 4 không có API CRUD riêng cho `Member`; nghiệp vụ chỉ cần kiểm tra thành viên tồn tại (`MemberExistsAsync`) và ghép tên/email khi xem danh sách đăng ký của sự kiện (`GetByEventAsync`), nên các truy vấn này đặt ngay trong `IRegistrationRepository` theo đúng nhu cầu sử dụng thực tế (tránh tạo interface thừa theo kiểu *YAGNI*).
   - Không dùng generic `IRepository<T>` vì mỗi Aggregate/entity có tập thao tác và truy vấn đặc thù (ví dụ `Event` cần lọc theo `clubId` + tìm kiếm + phân trang, `Registration` cần đếm đăng ký đang hoạt động và kiểm tra trùng `(MemberId, EventId)`). Một generic repository thường hoặc quá chung chung (rò rỉ `IQueryable` ra lớp Application) hoặc buộc mọi entity phải phơi ra cả những thao tác không nên có (như xóa cứng `Registration`).

2. **`IUnitOfWork` có cần thiết không khi `DbContext` đã là Unit of Work? Nêu một lý do giữ và một lý do bỏ.**
   - **Lý do giữ:** Giữ cho lớp `Application` hoàn toàn độc lập với EF Core (`DbContext`), giúp dễ viết unit test bằng Moq (`Mock<IUnitOfWork>` kiểm tra `SaveChangesAsync` được gọi đúng 1 lần hoặc không gọi khi vi phạm luật nghiệp vụ) và gom nhiều thay đổi từ nhiều repository vào một transaction rõ ràng.
   - **Lý do bỏ:** `DbContext` bản thân đã triển khai sẵn cả Repository (`DbSet<T>`) lẫn Unit of Work (`SaveChangesAsync`). Với các ứng dụng nhỏ hoặc khi chấp nhận lớp `Application` dùng trực tiếp `DbContext` (hoặc một `IAppDbContext` mỏng), việc bọc thêm `IUnitOfWork` tạo thêm boilerplate và có thể che mất một số tính năng mạnh của EF Core.

## Quy trình nộp bài

Làm trên nhánh `feature/ch04-<mssv>`, mỗi tính năng một commit theo Conventional Commits (ví dụ `feat(db): add EF Core mappings and Init migration`), rồi mở Pull Request về `main`, mô tả đủ what, why, how to test.
