using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    public struct CourseExercise
    {
        public string question;
        public string[] choices;
        public int correctIndex;
        public string solution;
    }

    public sealed class CourseSpec
    {
        public string courseId;
        public string courseCode;
        public string courseName;
        public string buildingName;
        public string roomCode;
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
                courseId = "CRS_AI", courseCode = "CSC14003", courseName = "Cơ sở Trí tuệ Nhân tạo", buildingName = "Tòa E",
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
                courseId = "CRS_DHMT", courseCode = "CSC12003", courseName = "Đồ họa Máy tính Cơ bản", buildingName = "Tòa F",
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

        public static string GetRoomCode(CourseSpec spec)
        {
            if (spec == null) return "B204";
            if (!string.IsNullOrEmpty(spec.roomCode)) return spec.roomCode;
            return spec.courseId switch
            {
                "CRS_GT1B" => "C101",
                "CRS_DSTT" => "B204",
                "CRS_NMLT" => "E301",
                "CRS_KTLT" => "E102",
                "CRS_CTDL" => "F101",
                "CRS_CSDL" => "E304",
                "CRS_HDH" => "F102",
                "CRS_MMT" => "G201",
                "CRS_HTMT" => "B105",
                "CRS_AI" => "E302",
                "CRS_CNPM" => "F202",
                "CRS_VLDC" => "D102",
                "CRS_TRIET" => "A102",
                "CRS_XSTK" => "C105",
                "CRS_TRR" => "B201",
                "CRS_OOP" => "E202",
                "CRS_TTHCM" => "A201",
                "CRS_AVCN" => "D204",
                "CRS_DHMT" => "F204",
                "CRS_ATBM" => "G203",
                _ => "B101"
            };
        }

        public static string NormalizeBuildingName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Tòa B";
            if (raw.Contains("Tòa A") || raw.Contains("Giảng đường A")) return "Tòa A";
            if (raw.Contains("Tòa B") || raw.Contains("B204")) return "Tòa B";
            if (raw.Contains("Tòa C")) return "Tòa C";
            if (raw.Contains("Tòa D")) return "Tòa D";
            if (raw.Contains("Tòa E")) return "Tòa E";
            if (raw.Contains("Tòa F")) return "Tòa F";
            if (raw.Contains("Tòa G")) return "Tòa G";
            if (raw.Contains("Tòa I")) return "Tòa F";
            return raw;
        }

        public static bool IsCalculusCourse(CourseSpec spec)
        {
            if (spec == null) return false;
            return spec.courseId == "CRS_GT1B" ||
                   (!string.IsNullOrEmpty(spec.courseName) &&
                    (spec.courseName.Contains("Giải tích") || spec.courseName.Contains("Vi tích phân")));
        }

        public static int GetTodayScheduledCourseIndex(SaveSlotData slot, int dayIndex)
        {
            if (slot == null || slot.registeredCourseIds == null || slot.registeredCourseIds.Count == 0)
                return -1;
            int safeDay = Mathf.Max(1, dayIndex);
            return (safeDay - 1) % slot.registeredCourseIds.Count;
        }

        public static CourseSpec GetTodayScheduledCourse(SaveSlotData slot, int dayIndex)
        {
            int idx = GetTodayScheduledCourseIndex(slot, dayIndex);
            if (idx < 0 || idx >= slot.registeredCourseIds.Count) return null;
            return FindById(slot.registeredCourseIds[idx]);
        }

        public static CourseExercise[] GetExercisesForCourse(CourseSpec spec)
        {
            if (spec == null) return System.Array.Empty<CourseExercise>();
            var first = new CourseExercise
            {
                question = spec.boardQuestion,
                choices = spec.boardChoices ?? new[] { "A", "B", "C", "D" },
                correctIndex = spec.correctIndex,
                solution = spec.chalkSolution
            };

            (CourseExercise second, CourseExercise third) = spec.courseId switch
            {
                "CRS_GT1B" => (
                    new CourseExercise
                    {
                        question = "Tính nguyên hàm bất định ∫ 3x² dx bằng bao nhiêu?",
                        choices = new[] { "x³ + C", "6x + C", "3x³ + C", "x² + C" },
                        correctIndex = 0,
                        solution = "∫ 3x² dx = 3 · (x³/3) + C = x³ + C"
                    },
                    new CourseExercise
                    {
                        question = "Giới hạn lim(x→0) (sin x) / x có giá trị bằng:",
                        choices = new[] { "0", "1", "∞", "Không tồn tại" },
                        correctIndex = 1,
                        solution = "Giới hạn cơ bản Vi tích phân: lim(x→0) sin(x)/x = 1"
                    }
                ),
                "CRS_KTLT" => (
                    new CourseExercise
                    {
                        question = "Trong C/C++, toán tử nào lấy địa chỉ bộ nhớ của một biến?",
                        choices = new[] { "*", "&", "->", "::" },
                        correctIndex = 1,
                        solution = "&x trả về địa chỉ của biến x; *p giải tham chiếu con trỏ"
                    },
                    new CourseExercise
                    {
                        question = "Hàm đệ quy bắt buộc phải có thành phần nào để không lặp vô tận?",
                        choices = new[] { "Biến toàn cục", "Điều kiện dừng (Base case)", "Vòng lặp for", "Con trỏ hàm" },
                        correctIndex = 1,
                        solution = "Mọi hàm đệ quy phải tiến dần về Base Case để thoát"
                    }
                ),
                "CRS_DS1" => (
                    new CourseExercise
                    {
                        question = "Ma trận đơn vị cấp 2 (I₂) có định thức det(I₂) bằng:",
                        choices = new[] { "0", "1", "2", "-1" },
                        correctIndex = 1,
                        solution = "det(I_n) = 1 với mọi cấp n ≥ 1"
                    },
                    new CourseExercise
                    {
                        question = "Hai vector u và v khác 0 vuông góc khi tích vô hướng u · v bằng:",
                        choices = new[] { "1", "-1", "0", "||u||·||v||" },
                        correctIndex = 2,
                        solution = "u ⊥ v ⇔ u · v = ||u||·||v||·cos(90°) = 0"
                    }
                ),
                "CRS_VLDC1" => (
                    new CourseExercise
                    {
                        question = "Công cơ học của lực F không đổi làm vật dịch chuyển s theo hướng lực:",
                        choices = new[] { "A = F / s", "A = F · s", "A = m · v²", "A = F · t" },
                        correctIndex = 1,
                        solution = "Khi F cùng hướng dịch chuyển s: A = F · s · cos(0°) = F · s"
                    },
                    new CourseExercise
                    {
                        question = "Đơn vị chuẩn SI của động lượng p = m · v là gì?",
                        choices = new[] { "kg·m/s", "N/m²", "Joule (J)", "Watt (W)" },
                        correctIndex = 0,
                        solution = "p = m·v nên đơn vị là kg·m/s"
                    }
                ),
                "CRS_NMLT" => (
                    new CourseExercise
                    {
                        question = "Kiểu dữ liệu nào lưu giá trị đúng/sai (true/false) trong lập trình?",
                        choices = new[] { "int", "float", "bool", "char" },
                        correctIndex = 2,
                        solution = "bool biểu diễn hai trạng thái logic true / false"
                    },
                    new CourseExercise
                    {
                        question = "Kết quả của phép chia lấy dư 17 % 5 là bao nhiêu?",
                        choices = new[] { "3", "2", "5", "1" },
                        correctIndex = 1,
                        solution = "17 = 3 × 5 + 2 ⇒ 17 % 5 = 2"
                    }
                ),
                "CRS_TDCK" => (
                    new CourseExercise
                    {
                        question = "Trong hệ 5 câu chuẩn, nhịp hít thở hợp lý cho chạy sức bền là:",
                        choices = new[] { "Nín thở hoàn toàn", "Hít mũi thở miệng đều đặn", "Thở gấp liên tục", "Chỉ thở bằng mũi khi chạy" },
                        correctIndex = 1,
                        solution = "Giữ nhịp thở sâu, đều giúp cung cấp oxy ổn định cho cơ bắp"
                    },
                    new CourseExercise
                    {
                        question = "Thời gian khởi động khớp trước khi vận động mạnh tối thiểu khoảng:",
                        choices = new[] { "30 giây", "5–10 phút", "60 phút", "Không cần khởi động" },
                        correctIndex = 1,
                        solution = "Khởi động 5–10 phút giúp tăng tuần hoàn và tránh chấn thương"
                    }
                ),
                "CRS_PLDC" => (
                    new CourseExercise
                    {
                        question = "Văn bản nào có hiệu lực pháp lý cao nhất trong hệ thống pháp luật Việt Nam?",
                        choices = new[] { "Nghị định", "Thông tư", "Hiến pháp", "Quyết định" },
                        correctIndex = 2,
                        solution = "Hiến pháp là luật cơ bản của Nhà nước, có hiệu lực pháp lý cao nhất"
                    },
                    new CourseExercise
                    {
                        question = "Độ tuổi công dân Việt Nam đủ quyền bầu cử đại biểu Quốc hội là từ:",
                        choices = new[] { "16 tuổi", "18 tuổi trở lên", "21 tuổi trở lên", "25 tuổi" },
                        correctIndex = 1,
                        solution = "Công dân đủ 18 tuổi trở lên có quyền bầu cử theo Hiến pháp"
                    }
                ),
                "CRS_CTDL" => (
                    new CourseExercise
                    {
                        question = "Cấu trúc dữ liệu Stack hoạt động theo nguyên tắc nào?",
                        choices = new[] { "FIFO (Vào trước ra trước)", "LIFO (Vào sau ra trước)", "Ngẫu nhiên", "Ưu tiên nhỏ nhất" },
                        correctIndex = 1,
                        solution = "Stack là ngăn xếp LIFO: phần tử Push sau cùng sẽ được Pop đầu tiên"
                    },
                    new CourseExercise
                    {
                        question = "Độ phức tạp truy cập phần tử theo chỉ số a[i] trong mảng (Array) là:",
                        choices = new[] { "O(1)", "O(log n)", "O(n)", "O(n²)" },
                        correctIndex = 0,
                        solution = "Mảng lưu liên tiếp trong RAM nên tính địa chỉ trực tiếp trong O(1)"
                    }
                ),
                "CRS_MMT" => (
                    new CourseExercise
                    {
                        question = "Giao thức nào phân giải tên miền (domain) sang địa chỉ IP?",
                        choices = new[] { "HTTP", "DNS", "FTP", "SMTP" },
                        correctIndex = 1,
                        solution = "DNS (Domain Name System) ánh xạ tên miền thành địa chỉ IP"
                    },
                    new CourseExercise
                    {
                        question = "Cổng (Port) mặc định của giao thức HTTPS an toàn là:",
                        choices = new[] { "21", "80", "443", "8080" },
                        correctIndex = 2,
                        solution = "HTTP dùng cổng 80; HTTPS (TLS/SSL) dùng cổng 443"
                    }
                ),
                "CRS_CSDL" => (
                    new CourseExercise
                    {
                        question = "Khóa chính (Primary Key) trong một bảng quan hệ có đặc điểm gì?",
                        choices = new[] { "Có thể trùng lặp", "Được phép NULL", "Duy nhất và NOT NULL", "Chỉ gồm kiểu chuỗi" },
                        correctIndex = 2,
                        solution = "Primary Key định danh duy nhất mỗi dòng dữ liệu và không được NULL"
                    },
                    new CourseExercise
                    {
                        question = "Mệnh đề SQL nào dùng để lọc các nhóm sau khi thực hiện GROUP BY?",
                        choices = new[] { "WHERE", "HAVING", "ORDER BY", "DISTINCT" },
                        correctIndex = 1,
                        solution = "WHERE lọc từng dòng trước gom nhóm; HAVING lọc sau GROUP BY"
                    }
                ),
                "CRS_OOP" => (
                    new CourseExercise
                    {
                        question = "Tính chất nào che giấu dữ liệu nội bộ, chỉ mở phương thức truy cập an toàn?",
                        choices = new[] { "Đóng gói (Encapsulation)", "Kế thừa", "Nạp chồng toán tử", "Ép kiểu" },
                        correctIndex = 0,
                        solution = "Encapsulation dùng private/protected + getter/setter bảo vệ trạng thái"
                    },
                    new CourseExercise
                    {
                        question = "Từ khóa nào trong C#/Java dùng để tạo một thể hiện (object) mới từ lớp?",
                        choices = new[] { "class", "new", "this", "static" },
                        correctIndex = 1,
                        solution = "Toán tử new cấp phát đối tượng và gọi hàm khởi tạo (Constructor)"
                    }
                ),
                "CRS_TTHCM" => (
                    new CourseExercise
                    {
                        question = "Theo tư tưởng Hồ Chí Minh, động lực chủ chốt để học tập tốt là:",
                        choices = new[] { "Học để làm việc, làm người, phụng sự", "Học chỉ để thi qua môn", "Học thuộc lòng máy móc", "Chỉ đọc giáo trình cũ" },
                        correctIndex = 0,
                        solution = "Bác căn dặn: Học để làm việc, làm người, làm cán bộ phục vụ nhân dân"
                    },
                    new CourseExercise
                    {
                        question = "Phương châm kết hợp trong phương pháp học tập theo Bác Hồ là:",
                        choices = new[] { "Lý luận gắn liền với thực tiễn", "Chỉ lý thuyết thuần túy", "Tách rời thực hành", "Học tủ theo đề" },
                        correctIndex = 0,
                        solution = "Học đi đôi với hành, lý luận gắn liền thực tiễn"
                    }
                ),
                "CRS_AVCN" => (
                    new CourseExercise
                    {
                        question = "Trong tài liệu phần mềm, cụm từ 'Deprecated API' mang nghĩa gì?",
                        choices = new[] { "API mới ra mắt", "API lỗi thời, sắp ngừng hỗ trợ", "API chạy nhanh nhất", "API chỉ dùng nội bộ" },
                        correctIndex = 1,
                        solution = "Deprecated = đã lỗi thời, không nên dùng cho code mới"
                    },
                    new CourseExercise
                    {
                        question = "Thuật ngữ 'Stack Overflow' thường xảy ra do nguyên nhân nào sau đây?",
                        choices = new[] { "Đệ quy vô tận tràn bộ nhớ ngăn xếp", "Ổ cứng hết dung lượng", "Mất tín hiệu Wi-Fi", "Sai tên file ảnh" },
                        correctIndex = 0,
                        solution = "Đệ quy không có điểm dừng làm đầy Call Stack gây Stack Overflow"
                    }
                ),
                "CRS_DHMT" => (
                    new CourseExercise
                    {
                        question = "Hệ màu RGB kết hợp 3 kênh cơ bản nào để hiển thị trên màn hình?",
                        choices = new[] { "Đỏ – Vàng – Xanh dương", "Red – Green – Blue", "Cyan – Magenta – Yellow", "Hue – Alpha – Gamma" },
                        correctIndex = 1,
                        solution = "Màn hình dùng hệ màu cộng RGB (Red, Green, Blue)"
                    },
                    new CourseExercise
                    {
                        question = "Kênh Alpha (A) trong định dạng màu RGBA quy định thuộc tính gì?",
                        choices = new[] { "Độ bão hòa", "Độ trong suốt (Opacity)", "Độ phân giải", "Tốc độ khung hình" },
                        correctIndex = 1,
                        solution = "Alpha = 0 là trong suốt hoàn toàn, Alpha = 255/1.0 là đục hoàn toàn"
                    }
                ),
                "CRS_ATBM" => (
                    new CourseExercise
                    {
                        question = "Tấn công SQL Injection nhắm vào lỗ hổng ở lớp nào của ứng dụng?",
                        choices = new[] { "Phần cứng CPU", "Truy vấn CSDL chưa tham số hóa", "Cáp mạng LAN", "Tần số màn hình" },
                        correctIndex = 1,
                        solution = "Luôn dùng Prepared Statement / Parameterized Query để chặn SQLi"
                    },
                    new CourseExercise
                    {
                        question = "Xác thực 2 yếu tố (2FA) kết hợp những thành phần nào để bảo vệ tài khoản?",
                        choices = new[] { "Hai mật khẩu giống nhau", "Mật khẩu + mã OTP / thiết bị tin cậy", "Chỉ cần tên đăng nhập", "Lưu mật khẩu lên trình duyệt" },
                        correctIndex = 1,
                        solution = "2FA kết hợp thứ bạn biết (mật khẩu) và thứ bạn có (OTP/khoá bảo mật)"
                    }
                ),
                _ => (
                    new CourseExercise
                    {
                        question = $"Ôn tập trọng tâm môn {spec.courseName}: bước đầu tiên khi phân tích đề là?",
                        choices = new[] { "Xác định giả thiết & dữ kiện đề", "Đoán mò đáp án", "Bỏ qua đơn vị đo", "Chép đề lại" },
                        correctIndex = 0,
                        solution = "Xác định rõ dữ kiện và yêu cầu giúp chọn đúng phương pháp giải"
                    },
                    new CourseExercise
                    {
                        question = $"Sau khi giải xong bài tập {spec.courseName} trên bảng, cần kiểm tra điều gì?",
                        choices = new[] { "Đối chiếu điều kiện biên & kết quả", "Xóa ngay bài giải", "Không cần kiểm tra", "Đổi đề bài" },
                        correctIndex = 0,
                        solution = "Kiểm tra điều kiện biên giúp đảm bảo đáp án chính xác hoàn toàn"
                    }
                )
            };

            return new[] { first, second, third };
        }
    }
}
