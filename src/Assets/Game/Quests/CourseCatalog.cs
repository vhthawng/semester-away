using System.Collections.Generic;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    public sealed class CourseSpec
    {
        public string courseId;
        public string courseCode;
        public string courseName;
        public string buildingName;
        public string lectureIntro;
        public string boardQuestion;
        public string[] boardChoices;
        public int correctIndex;
        public string chalkSolution;
    }

    /// <summary>
    /// Canonical catalog of 20 HCMUS courses for RQ-04 (Course Registration: random 5 target picks)
    /// and RQ-03 (Classroom Lecture &amp; 1st-person Chalkboard exercises with 1-day per-course cooldown).
    /// </summary>
    public static class CourseCatalog
    {
        public static readonly CourseSpec[] AllCourses =
        {
            new CourseSpec
            {
                courseId = "CRS_GT1B", courseCode = "MTH00003", courseName = "Giải tích 1B", buildingName = "Tòa C",
                lectureIntro = "Hôm nay thầy ôn giới hạn cơ bản của hàm lượng giác khi x tiến dần về 0.",
                boardQuestion = "Tính giá trị giới hạn:  lim(x → 0) sin(3x) / x = ?",
                boardChoices = new[] { "0", "1", "3", "∞" },
                correctIndex = 2,
                chalkSolution = "lim(x→0) [sin(3x)/(3x)] · 3 = 1 · 3 = 3"
            },
            new CourseSpec
            {
                courseId = "CRS_DSTT", courseCode = "MTH00030", courseName = "Đại số Tuyến tính", buildingName = "Giảng đường B204",
                lectureIntro = "Định thức của tích hai ma trận vuông luôn bằng tích hai định thức tương ứng.",
                boardQuestion = "Cho A, B cấp 3 với det(A) = 2, det(B) = -5. Tính det(A · B):",
                boardChoices = new[] { "-3", "-10", "10", "7" },
                correctIndex = 1,
                chalkSolution = "det(A·B) = det(A)·det(B) = 2·(-5) = -10"
            },
            new CourseSpec
            {
                courseId = "CRS_NMLT", courseCode = "CSC10001", courseName = "Nhập môn Lập trình C++", buildingName = "Tòa E",
                lectureIntro = "Con trỏ lưu địa chỉ bộ nhớ; toán tử ++ ưu tiên tăng biến trước hay sau tùy vị trí.",
                boardQuestion = "Trong C++, cho int x = 5; int y = x++; Giá trị của (x, y) là bao nhiêu?",
                boardChoices = new[] { "x = 6, y = 5", "x = 6, y = 6", "x = 5, y = 5", "x = 5, y = 6" },
                correctIndex = 0,
                chalkSolution = "y = x++ gán x=5 cho y trước rồi mới tăng x lên 6"
            },
            new CourseSpec
            {
                courseId = "CRS_KTLT", courseCode = "CSC10002", courseName = "Kỹ thuật Lập trình", buildingName = "Tòa E",
                lectureIntro = "Hàm đệ quy phải có điều kiện dừng rõ ràng để tránh tràn ngăn xếp (Stack Overflow).",
                boardQuestion = "Đệ quy tính giai thừa n! với n ≥ 0 cần trường hợp cơ sở (base case) nào?",
                boardChoices = new[] { "n == 0 trả về 0", "n <= 1 trả về 1", "n < 0 trả về n", "Không cần dừng" },
                correctIndex = 1,
                chalkSolution = "if (n <= 1) return 1;  else return n * fact(n - 1);"
            },
            new CourseSpec
            {
                courseId = "CRS_CTDL", courseCode = "CSC10004", courseName = "Cấu trúc Dữ liệu & Giải thuật", buildingName = "Tòa F",
                lectureIntro = "Chia đôi không gian tìm kiếm ở mỗi bước giúp tìm kiếm nhị phân chạy cực nhanh.",
                boardQuestion = "Độ phức tạp trung bình của Tìm kiếm Nhị phân (Binary Search) trên mảng đã sắp xếp?",
                boardChoices = new[] { "O(1)", "O(n)", "O(log n)", "O(n²)" },
                correctIndex = 2,
                chalkSolution = "Mỗi bước chia đôi n → còn n/2^k = 1 ⇒ T(n) = O(log n)"
            },
            new CourseSpec
            {
                courseId = "CRS_CSDL", courseCode = "CSC10006", courseName = "Cơ sở Dữ liệu", buildingName = "Tòa E",
                lectureIntro = "Câu lệnh SQL SELECT lọc bản ghi trước khi gom nhóm bằng WHERE, lọc sau nhóm dùng HAVING.",
                boardQuestion = "Từ khóa SQL nào dùng để lọc dữ liệu sau khi đã thực hiện GROUP BY?",
                boardChoices = new[] { "WHERE", "ORDER BY", "DISTINCT", "HAVING" },
                correctIndex = 3,
                chalkSolution = "SELECT ... GROUP BY col HAVING COUNT(*) > 1;"
            },
            new CourseSpec
            {
                courseId = "CRS_HDH", courseCode = "CSC10007", courseName = "Hệ điều hành", buildingName = "Tòa F",
                lectureIntro = "Deadlock xảy ra khi các tiến trình chờ vòng tròn lẫn nhau mà không nhả tài nguyên.",
                boardQuestion = "Thuật toán điều phối CPU nào chạy tiến trình đến trước phục vụ trước?",
                boardChoices = new[] { "SJF", "FCFS (FIFO)", "Round Robin", "Priority" },
                correctIndex = 1,
                chalkSolution = "FCFS = First-Come, First-Served (hàng đợi FIFO)"
            },
            new CourseSpec
            {
                courseId = "CRS_MMT", courseCode = "CSC10008", courseName = "Mạng Máy tính", buildingName = "Tòa G",
                lectureIntro = "Giao thức tầng Transport quyết định việc truyền tin cậy hay tốc độ thời gian thực.",
                boardQuestion = "Giao thức nào đảm bảo truyền tin cậy theo cơ chế bắt tay 3 bước (3-way handshake)?",
                boardChoices = new[] { "UDP", "ICMP", "TCP", "ARP" },
                correctIndex = 2,
                chalkSolution = "TCP dùng SYN → SYN-ACK → ACK để thiết lập kết nối tin cậy"
            },
            new CourseSpec
            {
                courseId = "CRS_HTMT", courseCode = "CSC10009", courseName = "Hệ thống Máy tính", buildingName = "Tòa B",
                lectureIntro = "Trong biểu diễn nhị phân 8-bit không dấu, mỗi bit mang trọng số lũy thừa của 2.",
                boardQuestion = "Số nhị phân 0010 1010 trong hệ thập phân (base 10) bằng bao nhiêu?",
                boardChoices = new[] { "38", "42", "44", "52" },
                correctIndex = 1,
                chalkSolution = "32 + 8 + 2 = 42"
            },
            new CourseSpec
            {
                courseId = "CRS_AI", courseCode = "CSC14003", courseName = "Cơ sở Trí tuệ Nhân tạo", buildingName = "Tòa I",
                lectureIntro = "Thuật toán A* kết hợp chi phí đã đi g(n) và hàm ước lượng heuristic h(n).",
                boardQuestion = "Để A* luôn tìm được đường đi ngắn nhất trên đồ thị, hàm heuristic h(n) cần thỏa:",
                boardChoices = new[] { "h(n) ≤ chi phí thực tế (Admissible)", "h(n) = g(n)²", "h(n) càng lớn càng tốt", "h(n) < 0" },
                correctIndex = 0,
                chalkSolution = "f(n) = g(n) + h(n) với 0 ≤ h(n) ≤ h*(n) (Admissible)"
            },
            new CourseSpec
            {
                courseId = "CRS_CNPM", courseCode = "CSC13002", courseName = "Nhập môn Công nghệ Phần mềm", buildingName = "Tòa F",
                lectureIntro = "Phân tách trách nhiệm rõ ràng giúp mã nguồn dễ bảo trì và kiểm thử đơn vị.",
                boardQuestion = "Chữ 'S' trong nguyên lý thiết kế SOLID đại diện cho khái niệm nào?",
                boardChoices = new[] { "Single Responsibility Principle", "Static Binding", "Sequential Execution", "Shared Memory" },
                correctIndex = 0,
                chalkSolution = "S = Single Responsibility (Mỗi lớp chỉ 1 lý do thay đổi)"
            },
            new CourseSpec
            {
                courseId = "CRS_VLDC", courseCode = "PHY00001", courseName = "Vật lý Đại cương 1", buildingName = "Tòa D",
                lectureIntro = "Bảo toàn cơ năng áp dụng khi vật chỉ chịu tác dụng của các lực thế.",
                boardQuestion = "Định luật II Newton biểu diễn mối liên hệ giữa lực F, khối lượng m và gia tốc a là:",
                boardChoices = new[] { "F = m / a", "F = m · a", "F = ½ m · a²", "F = a / m" },
                correctIndex = 1,
                chalkSolution = "F→ = m · a→  (Đơn vị Newton: kg·m/s²)"
            },
            new CourseSpec
            {
                courseId = "CRS_TRIET", courseCode = "BAA00101", courseName = "Triết học Mác – Lênin", buildingName = "Giảng đường A",
                lectureIntro = "Quy luật lượng đổi dẫn đến chất đổi giải thích bước nhảy vọt trong phát triển.",
                boardQuestion = "Theo phép biện chứng duy vật, sự phát triển diễn ra thông qua yếu tố nào?",
                boardChoices = new[] { "Ngẫu nhiên thuần túy", "Đứng yên tuyệt đối", "Đấu tranh giữa các mặt đối lập", "Sao chép máy móc" },
                correctIndex = 2,
                chalkSolution = "Mâu thuẫn biện chứng là nguồn gốc vận động và phát triển"
            },
            new CourseSpec
            {
                courseId = "CRS_XSTK", courseCode = "MTH00040", courseName = "Xác suất Thống kê", buildingName = "Tòa C",
                lectureIntro = "Tổng xác suất của hai biến cố đối lập nhau trong không gian mẫu luôn bằng 1.",
                boardQuestion = "Tung đồng xu cân đối 2 lần liên tiếp. Xác suất để cả 2 lần đều ra mặt Ngửa là:",
                boardChoices = new[] { "1/2", "1/3", "1/4", "3/4" },
                correctIndex = 2,
                chalkSolution = "P(NN) = 1/2 · 1/2 = 1/4 = 0.25"
            },
            new CourseSpec
            {
                courseId = "CRS_TRR", courseCode = "MTH00041", courseName = "Toán Rời rạc", buildingName = "Giảng đường B204",
                lectureIntro = "Cây khung nhỏ nhất kết nối mọi đỉnh của đồ thị liên thông với ít cạnh nhất.",
                boardQuestion = "Một đồ thị dạng Cây (Tree) có 12 đỉnh thì có chính xác bao nhiêu cạnh?",
                boardChoices = new[] { "10", "11", "12", "13" },
                correctIndex = 1,
                chalkSolution = "Cây n đỉnh luôn có đúng n - 1 cạnh ⇒ 12 - 1 = 11 cạnh"
            },
            new CourseSpec
            {
                courseId = "CRS_OOP", courseCode = "CSC10003", courseName = "Lập trình Hướng đối tượng", buildingName = "Tòa E",
                lectureIntro = "Đa hình động (Polymorphism) cho phép lớp con ghi đè hành vi phương thức ảo.",
                boardQuestion = "Từ khóa nào trong Java/C# dùng để lớp con kế thừa từ một lớp cha?",
                boardChoices = new[] { "import", "extends / :", "virtual", "using" },
                correctIndex = 1,
                chalkSolution = "Java: class Child extends Parent  |  C#: class Child : Parent"
            },
            new CourseSpec
            {
                courseId = "CRS_TTHCM", courseCode = "BAA00003", courseName = "Tư tưởng Hồ Chí Minh", buildingName = "Giảng đường A",
                lectureIntro = "Sinh viên học tập suốt đời gắn lý luận với thực tiễn phục vụ đất nước.",
                boardQuestion = "Theo Bác Hồ, hai phẩm chất cốt lõi luôn đi đôi của người cán bộ, sinh viên là:",
                boardChoices = new[] { "Nhanh và Khỏe", "Đức và Tài", "Lý thuyết và Giấy tờ", "Kinh nghiệm và Thâm niên" },
                correctIndex = 1,
                chalkSolution = "'Có tài mà không có đức là người vô dụng; có đức mà không có tài làm việc gì cũng khó'"
            },
            new CourseSpec
            {
                courseId = "CRS_AVCN", courseCode = "ADD00031", courseName = "Anh văn Chuyên ngành 1", buildingName = "Tòa D",
                lectureIntro = "Đọc tài liệu kỹ thuật tiếng Anh chuẩn xác giúp tra cứu API nhanh hơn gấp bội.",
                boardQuestion = "Thuật ngữ 'Null Reference Exception' trong lập trình có nghĩa gần nhất là gì?",
                boardChoices = new[] { "Tràn bộ nhớ đệm", "Lỗi truy cập tham chiếu rỗng", "Sai cú pháp dấu chấm phẩy", "Mất kết nối mạng" },
                correctIndex = 1,
                chalkSolution = "Null Reference = Tham chiếu chưa trỏ tới đối tượng hợp lệ"
            },
            new CourseSpec
            {
                courseId = "CRS_DHMT", courseCode = "CSC12003", courseName = "Đồ họa Máy tính Cơ bản", buildingName = "Tòa I",
                lectureIntro = "Hệ tọa độ 2D/3D biến đổi điểm bằng nhân ma trận tịnh tiến, xoay và tỉ lệ.",
                boardQuestion = "Trong đồ họa pixel, kỹ thuật phóng ảnh giữ cạnh sắc nét không bị mờ nhòe gọi là:",
                boardChoices = new[] { "Point / Nearest Filtering", "Gaussian Blur", "Motion Vector", "Anisotropic 16x" },
                correctIndex = 0,
                chalkSolution = "FilterMode.Point giữ nguyên khối pixel sắc nét chuẩn 32-bit Hi-Bit"
            },
            new CourseSpec
            {
                courseId = "CRS_ATBM", courseCode = "CSC15006", courseName = "An toàn Bảo mật Hệ thống", buildingName = "Tòa G",
                lectureIntro = "Không bao giờ lưu mật khẩu dạng plain-text; luôn dùng hàm băm kèm muối (Salt).",
                boardQuestion = "Mô hình CIA Triad trong bảo mật thông tin là viết tắt của 3 trụ cột nào?",
                boardChoices = new[] { "Code, Input, API", "Confidentiality, Integrity, Availability", "Cache, Index, Array", "Client, Internet, Auth" },
                correctIndex = 1,
                chalkSolution = "Confidentiality (Bảo mật) · Integrity (Toàn vẹn) · Availability (Sẵn sàng)"
            }
        };

        public static CourseSpec FindById(string courseId)
        {
            if (string.IsNullOrEmpty(courseId)) return null;
            for (int i = 0; i < AllCourses.Length; i++)
            {
                if (AllCourses[i].courseId == courseId)
                    return AllCourses[i];
            }
            return null;
        }

        public static List<string> PickRandomTargetCourseIds(int count = 5)
        {
            var indices = new List<int>(AllCourses.Length);
            for (int i = 0; i < AllCourses.Length; i++)
                indices.Add(i);

            for (int i = indices.Count - 1; i > 0; i--)
            {
                int swap = Random.Range(0, i + 1);
                (indices[i], indices[swap]) = (indices[swap], indices[i]);
            }

            int take = Mathf.Clamp(count, 1, indices.Count);
            var picked = new List<string>(take);
            for (int i = 0; i < take; i++)
                picked.Add(AllCourses[indices[i]].courseId);
            return picked;
        }
    }
}
