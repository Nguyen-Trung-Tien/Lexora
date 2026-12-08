namespace Lexora.Presentation.Services;

public partial class LocalizationService
{
    private static void RegisterDashboard(Dictionary<string, string> vi, Dictionary<string, string> en)
    {
        // ==========================================
        // Dashboard — vi-VN (Tiếng Việt)
        // ==========================================
        // Dashboard
        vi["Dashboard_StartReview"] = "Ôn tập ngay";
        vi["Dashboard_QuickPractice"] = "Kiểm tra nhanh";
        vi["Dashboard_DueToday"] = "Cần ôn hôm nay";
        vi["Dashboard_Streak"] = "Chuỗi ngày học";
        vi["Dashboard_HeatmapSubtitle"] = "Theo dõi tính kiên trì và thói quen ôn tập của bạn mỗi ngày";
        vi["Dashboard_HeatmapLess"] = "Ít";
        vi["Dashboard_HeatmapMore"] = "Nhiều";
        vi["Dashboard_ReviewedToday"] = "Đã ôn hôm nay:";
        vi["Dashboard_DaysUnit"] = "ngày";
        vi["Dashboard_CefrBreakdown"] = "Phân bố theo cấp độ CEFR";
        // Dashboard Analytics & Cards
        // Newly Added Dashboard
        vi["Dashboard_StudyPlannerAction"] = "Lộ trình học";
        vi["Dashboard_ListeningLabAction"] = "Luyện nghe";
        vi["Dashboard_Subtitle"] = "Tổng quan tiến độ học tập, từ đến hạn và mục tiêu mỗi ngày";
        vi["Dashboard_GreetingMorning"] = "Chào buổi sáng, bạn học!";
        vi["Dashboard_GreetingAfternoon"] = "Chào buổi chiều, bạn học!";
        vi["Dashboard_GreetingEvening"] = "Chào buổi tối, bạn học!";
        // Dashboard Intelligence & Forgetting Curve
        // Dashboard Study Session Types
        vi["Session_SpacedRepetition"] = "Ôn tập ngắt quãng (SM-2)";
        vi["Session_LearnNew"] = "Học từ vựng mới";
        vi["Session_Difficult"] = "Từ khó & Hay quên";
        vi["Session_ByTopic"] = "Ôn theo chủ đề";
        vi["Session_CustomSelection"] = "Ôn từ chọn lọc";
        vi["Session_QuickPractice"] = "Luyện trắc nghiệm nhanh";
        vi["Session_TestMultipleChoice"] = "Bài thi trắc nghiệm";
        vi["Session_TestFillBlank"] = "Bài thi điền từ";
        vi["Session_TestListening"] = "Bài thi luyện nghe";
        // Data Health Center
        vi["DataHealth_Title"] = "Trung tâm Sức khỏe Dữ liệu & SQLite";
        vi["DataHealth_Subtitle"] = "Chẩn đoán toàn vẹn, tối ưu hóa phân mảnh và sửa chữa dữ liệu tự động";
        vi["DataHealth_HealthScore"] = "Điểm sức khỏe cơ sở dữ liệu";
        vi["DataHealth_Optimal"] = "Tối ưu";
        vi["DataHealth_Good"] = "Tốt";
        vi["DataHealth_NeedsMaintenance"] = "Cần bảo trì";
        vi["DataHealth_Critical"] = "Nguy cấp";
        vi["DataHealth_RunDiagnostics"] = "Chạy chẩn đoán";
        vi["DataHealth_RepairAndOptimize"] = "Tối ưu & Sửa lỗi (1-Click)";
        vi["DataHealth_IntegrityStatus"] = "Toàn vẹn SQLite (Integrity)";
        vi["DataHealth_DbSize"] = "Kích thước cơ sở dữ liệu";
        vi["DataHealth_PageStats"] = "Số trang & Phân mảnh";
        vi["DataHealth_Reclaimable"] = "Dung lượng có thể giải phóng";
        vi["DataHealth_Orphans"] = "Bản ghi mồ côi (Orphan Records)";
        vi["DataHealth_AudioCache"] = "Bộ nhớ đệm âm thanh TTS";
        vi["DataHealth_ClearAudioCache"] = "Xóa bộ đệm âm thanh";
        vi["DataHealth_AudioCleared"] = "Đã giải phóng {0} bộ đệm âm thanh";
        vi["DataHealth_RepairSuccess"] = "Tối ưu hóa và sửa lỗi hoàn tất thành công!";
        vi["DataHealth_StatusAnalyzing"] = "Đang phân tích cấu trúc và bản ghi SQLite...";
        vi["DataHealth_StatusOptimizing"] = "Đang tối ưu hóa, dọn dẹp bản ghi mồ côi và thực thi SQLite VACUUM...";
        vi["DataHealth_StatusClearingAudio"] = "Đang xóa các tệp âm thanh trong bộ nhớ đệm...";
        vi["DataHealth_DiagnosticsComplete"] = "Chẩn đoán hoàn tất. Điểm sức khỏe: {0}/100 ({1}).";
        // Study Planner
        vi["StudyPlanner_Title"] = "Kế hoạch Học tập & Lộ trình Mục tiêu";
        vi["StudyPlanner_Subtitle"] = "Phân bổ mục tiêu hàng ngày, theo dõi tiến độ và tối ưu lộ trình thi";
        vi["StudyPlanner_GoalCardTitle"] = "Mục tiêu Chứng chỉ & Kế hoạch";
        vi["StudyPlanner_ExamTarget"] = "Kỳ thi mục tiêu";
        vi["StudyPlanner_TargetScore"] = "Điểm số mục tiêu";
        vi["StudyPlanner_TargetDate"] = "Ngày thi dự kiến";
        vi["StudyPlanner_DailyMinutes"] = "Thời gian học mỗi ngày (phút)";
        vi["StudyPlanner_DailyNewWords"] = "Số từ mới mỗi ngày";
        vi["StudyPlanner_DailyReviews"] = "Chỉ tiêu ôn tập mỗi ngày";
        vi["StudyPlanner_SaveGoal"] = "Lưu mục tiêu";
        vi["StudyPlanner_GoalSaved"] = "Mục tiêu học tập đã được cập nhật thành công!";
        vi["StudyPlanner_TodayPlan"] = "Lộ trình học hôm nay";
        vi["StudyPlanner_OverallProgress"] = "Tiến độ ngày";
        vi["StudyPlanner_DaysRemaining"] = "Còn lại {0} ngày";
        vi["StudyPlanner_PacingOnTrack"] = "Đúng tiến độ";
        vi["StudyPlanner_PacingBehind"] = "Cần tăng tốc";
        vi["StudyPlanner_PacingAhead"] = "Vượt tiến độ";
        vi["StudyPlanner_OpenTask"] = "Mở";
        vi["StudyPlanner_TargetScorePlaceholder"] = "VD: 750+, 7.0, B2";
        // Learning Intelligence
        vi["LearningIntel_AccuracySuffix"] = "chính xác";
        vi["LearningIntel_InsufficientData"] = "Chưa đủ dữ liệu";
        vi["LearningIntel_VelocityFormat"] = "+{0} từ/tuần ({1} đã học, {2} thành thạo)";
        vi["LearningIntel_VelocityZero"] = "+0 từ/tuần";
        vi["LearningIntel_Evaluating"] = "Đang đánh giá";
        vi["LearningIntel_ConfidenceFormat"] = "Độ tin cậy: {0}%";
        vi["LearningIntel_MasteryFormat"] = "Độ phủ: {0}%";
        vi["LearningIntel_DaysToMilestoneFormat"] = "~{0} ngày tới mốc kế tiếp";
        vi["LearningIntel_MilestoneReached"] = "Đã đạt ngưỡng mục tiêu";
        // Contextual Help Tips on Screens
        // Phase 4 Command Center
        vi["Dashboard_EmptyTitle"] = "Chưa có dữ liệu học tập";
        vi["Dashboard_EmptyDescription"] = "Thêm từ vựng vào Lexicon Workspace hoặc tạo lộ trình học để bắt đầu.";
        vi["Dashboard_EmptyAction"] = "Mở Lexicon Workspace";
        vi["Dashboard_HeroTitle"] = "Tải nhận thức hôm nay";
        vi["Dashboard_AccuracyLabel"] = "Độ chính xác";
        vi["Dashboard_StartFsrsCta"] = "Bắt đầu phiên FSRS ngay";
        vi["Dashboard_Heatmap365Title"] = "Bản đồ nhiệt hoạt động (365 ngày)";
        vi["Dashboard_AtRiskTitle"] = "Từ vựng có nguy cơ quên (At-Risk)";
        vi["Dashboard_AtRiskSubtitle"] = "Phát hiện tự động bởi Closed-Loop Learning";
        vi["Dashboard_AtRiskEmpty"] = "Tuyệt vời! Hiện không có từ vựng nào ở trạng thái At-Risk.";
        vi["Dashboard_PlannerTitle"] = "Kế hoạch học tập hôm nay";
        vi["Dashboard_PlannerSubtitle"] = "Danh sách nhiệm vụ cá nhân hóa";
        vi["Dashboard_PlannerEmpty"] = "Chưa có nhiệm vụ hôm nay. Nhấn biểu tượng cài đặt để thiết lập mục tiêu.";

        // ==========================================
        // Dashboard — en-US (English)
        // ==========================================
        // Dashboard
        en["Dashboard_StartReview"] = "Start Today's Review";
        en["Dashboard_QuickPractice"] = "Quick Practice Test";
        en["Dashboard_DueToday"] = "Due For Review";
        en["Dashboard_Streak"] = "Day Streak";
        en["Dashboard_HeatmapSubtitle"] = "Track your daily study consistency and review habit over time";
        en["Dashboard_HeatmapLess"] = "Less";
        en["Dashboard_HeatmapMore"] = "More";
        en["Dashboard_ReviewedToday"] = "Reviewed Today:";
        en["Dashboard_DaysUnit"] = "days";
        en["Dashboard_CefrBreakdown"] = "CEFR Level Breakdown";
        // Dashboard Analytics & Cards
        // Newly Added Dashboard
        en["Dashboard_StudyPlannerAction"] = "Study Planner";
        en["Dashboard_ListeningLabAction"] = "Listening Lab";
        en["Dashboard_Subtitle"] = "Daily progress, due reviews, and study goals at a glance";
        en["Dashboard_GreetingMorning"] = "Good morning, Learner!";
        en["Dashboard_GreetingAfternoon"] = "Good afternoon, Learner!";
        en["Dashboard_GreetingEvening"] = "Good evening, Learner!";
        // Dashboard Intelligence & Forgetting Curve
        // Dashboard Study Session Types
        en["Session_SpacedRepetition"] = "Spaced Repetition (SM-2)";
        en["Session_LearnNew"] = "Learn New Words";
        en["Session_Difficult"] = "Challenging Words";
        en["Session_ByTopic"] = "Topic Review";
        en["Session_CustomSelection"] = "Selected Words Review";
        en["Session_QuickPractice"] = "Quick Practice";
        en["Session_TestMultipleChoice"] = "Multiple Choice Test";
        en["Session_TestFillBlank"] = "Fill in the Blank Test";
        en["Session_TestListening"] = "Listening Test";
        // Data Health Center
        en["DataHealth_Title"] = "Data Health & SQLite Center";
        en["DataHealth_Subtitle"] = "Integrity diagnostics, fragmentation optimization, and automatic data repair";
        en["DataHealth_HealthScore"] = "Database Health Score";
        en["DataHealth_Optimal"] = "Optimal";
        en["DataHealth_Good"] = "Good";
        en["DataHealth_NeedsMaintenance"] = "Needs Maintenance";
        en["DataHealth_Critical"] = "Critical";
        en["DataHealth_RunDiagnostics"] = "Run Diagnostics";
        en["DataHealth_RepairAndOptimize"] = "Optimize & Repair (1-Click)";
        en["DataHealth_IntegrityStatus"] = "SQLite Integrity";
        en["DataHealth_DbSize"] = "Database Size";
        en["DataHealth_PageStats"] = "Pages & Fragmentation";
        en["DataHealth_Reclaimable"] = "Reclaimable Free Space";
        en["DataHealth_Orphans"] = "Orphan Records";
        en["DataHealth_AudioCache"] = "TTS Audio Cache";
        en["DataHealth_ClearAudioCache"] = "Clear Audio Cache";
        en["DataHealth_AudioCleared"] = "Freed {0} audio cache";
        en["DataHealth_RepairSuccess"] = "Optimization and data repair completed successfully!";
        en["DataHealth_StatusAnalyzing"] = "Analyzing SQLite schema and records...";
        en["DataHealth_StatusOptimizing"] = "Optimizing, cleaning orphans and executing SQLite VACUUM...";
        en["DataHealth_StatusClearingAudio"] = "Clearing cached audio files...";
        en["DataHealth_DiagnosticsComplete"] = "Diagnostics complete. Health score: {0}/100 ({1}).";
        // Study Planner
        en["StudyPlanner_Title"] = "Study Planner & Goal Curriculum";
        en["StudyPlanner_Subtitle"] = "Paced daily milestones, progress tracking, and exam roadmap";
        en["StudyPlanner_GoalCardTitle"] = "Target Exam & Study Goal";
        en["StudyPlanner_ExamTarget"] = "Target Exam";
        en["StudyPlanner_TargetScore"] = "Target Score";
        en["StudyPlanner_TargetDate"] = "Target Date";
        en["StudyPlanner_DailyMinutes"] = "Daily Study Time (minutes)";
        en["StudyPlanner_DailyNewWords"] = "Daily New Words Target";
        en["StudyPlanner_DailyReviews"] = "Daily Review Target";
        en["StudyPlanner_SaveGoal"] = "Save Goal";
        en["StudyPlanner_GoalSaved"] = "Study goal updated successfully!";
        en["StudyPlanner_TodayPlan"] = "Today's Study Plan";
        en["StudyPlanner_OverallProgress"] = "Daily Progress";
        en["StudyPlanner_DaysRemaining"] = "{0} days remaining";
        en["StudyPlanner_PacingOnTrack"] = "On Track";
        en["StudyPlanner_PacingBehind"] = "Behind Schedule";
        en["StudyPlanner_PacingAhead"] = "Ahead of Schedule";
        en["StudyPlanner_OpenTask"] = "Open";
        en["StudyPlanner_TargetScorePlaceholder"] = "e.g. 750+, 7.0, B2";
        // Learning Intelligence
        en["LearningIntel_AccuracySuffix"] = "accuracy";
        en["LearningIntel_InsufficientData"] = "Insufficient data";
        en["LearningIntel_VelocityFormat"] = "+{0} words/wk ({1} learned, {2} mastered)";
        en["LearningIntel_VelocityZero"] = "+0 words/wk";
        en["LearningIntel_Evaluating"] = "Evaluating";
        en["LearningIntel_ConfidenceFormat"] = "Confidence: {0}%";
        en["LearningIntel_MasteryFormat"] = "Mastery: {0}%";
        en["LearningIntel_DaysToMilestoneFormat"] = "~{0} days to next milestone";
        en["LearningIntel_MilestoneReached"] = "Target milestone reached";
        // Contextual Help Tips on Screens
        // Phase 4 Command Center
        en["Dashboard_EmptyTitle"] = "No learning data yet";
        en["Dashboard_EmptyDescription"] = "Add vocabulary in Lexicon Workspace or create a study roadmap to get started.";
        en["Dashboard_EmptyAction"] = "Open Lexicon Workspace";
        en["Dashboard_HeroTitle"] = "Today's Cognitive Load";
        en["Dashboard_AccuracyLabel"] = "Accuracy";
        en["Dashboard_StartFsrsCta"] = "Start FSRS Session Now";
        en["Dashboard_Heatmap365Title"] = "365-Day Activity Heatmap";
        en["Dashboard_AtRiskTitle"] = "At-Risk Vocabulary";
        en["Dashboard_AtRiskSubtitle"] = "Automatically detected by Closed-Loop Learning";
        en["Dashboard_AtRiskEmpty"] = "Great job! No vocabulary items are currently at risk.";
        en["Dashboard_PlannerTitle"] = "Daily Study Planner";
        en["Dashboard_PlannerSubtitle"] = "Personalized daily checklist";
        en["Dashboard_PlannerEmpty"] = "No tasks scheduled today. Open planner settings to configure your goal.";
    }
}
