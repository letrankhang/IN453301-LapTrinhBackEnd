INSERT INTO members (full_name, email) VALUES
 ('Nguyễn Văn An','an@example.com'), ('Trần Thị Bình','binh@example.com'),
 ('Lê Hoàng Cường','cuong@example.com'), ('Phạm Minh Dũng','dung@example.com'),
 ('Võ Thị Em','em@example.com');          -- người này KHÔNG đăng ký khoá nào

INSERT INTO courses (title, capacity) VALUES
 ('Lập trình C# cơ bản',30), ('ASP.NET Core Web API',25),
 ('PostgreSQL thực hành',20), ('Docker nhập môn',15);   -- khoá này chưa có phiếu

INSERT INTO registrations (member_id, course_id, status) VALUES
 (1,1,'confirmed'), (1,2,'pending'), (2,1,'confirmed'),
 (2,3,'cancelled'), (3,2,'confirmed'), (4,3,DEFAULT);