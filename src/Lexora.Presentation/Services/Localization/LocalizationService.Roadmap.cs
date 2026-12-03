namespace Lexora.Presentation.Services;

public partial class LocalizationService
{
    private static void RegisterRoadmap(Dictionary<string, string> vi, Dictionary<string, string> en)
    {
        // ==========================================
        // Roadmap — vi-VN (Tiếng Việt)
        // ==========================================
        // Interactive Learning Roadmap
        vi["Roadmap_Title"] = "Lộ trình Ôn luyện Cá nhân hóa";
        vi["Roadmap_Subtitle"] = "Quy trình học thích ứng, trực quan hóa cây kỹ năng kết hợp thuật toán SM-2/FSRS";
        vi["Roadmap_CreateGoal"] = "Tạo lộ trình";
        vi["Roadmap_ExamTarget"] = "Mục tiêu Chứng chỉ";
        vi["Roadmap_CurrentScore"] = "Điểm khởi điểm";
        vi["Roadmap_TargetScore"] = "Mục tiêu điểm số";
        vi["Roadmap_DurationWeeks"] = "Thời gian ôn luyện (Tuần)";
        vi["Roadmap_GenerateButton"] = "Sinh lộ trình thích ứng";
        vi["Roadmap_DaysRemaining"] = "Ngày còn lại";
        vi["Roadmap_OverallProgress"] = "Tiến độ toàn diện";
        vi["Roadmap_MasteredNodes"] = "Nút kỹ năng đã làm chủ";
        vi["Roadmap_NodeStatus_Locked"] = "Đang khóa";
        vi["Roadmap_NodeStatus_Available"] = "Sẵn sàng học";
        vi["Roadmap_NodeStatus_InProgress"] = "Đang tiến hành";
        vi["Roadmap_NodeStatus_Mastered"] = "Đã làm chủ";
        vi["Roadmap_ActionLearn"] = "Học ngay";
        vi["Roadmap_EmptyState"] = "Chưa có lộ trình học tập nào được kích hoạt";
        vi["Roadmap_EmptyStateDesc"] = "Chọn kỳ thi mục tiêu (TOEIC, IELTS, VSTEP) để thuật toán khởi tạo cây kỹ năng thích ứng phù hợp với bạn.";
        vi["Roadmap_SelectNodePlaceholder"] = "Chọn một bài học";
        vi["Roadmap_SelectNodeDesc"] = "Nhấp vào một nốt trên bản đồ tiến trình để xem nội dung ôn tập và kiểm tra.";
        vi["Roadmap_SyncProgress"] = "Đồng bộ";
        vi["Roadmap_UpNextTitle"] = "Bài học tiếp theo của bạn";
        vi["Roadmap_LinkedTopic"] = "Chủ đề liên kết";
        vi["Roadmap_ViewInVocab"] = "Xem trong từ điển";
        vi["Roadmap_DashboardWidgetTitle"] = "Lộ trình học tập cá nhân";
        vi["Roadmap_ContinueRoadmap"] = "Tiếp tục học";
        vi["Roadmap_ReturnToRoadmap"] = "Quay lại Lộ trình";
        vi["Roadmap_ViewTrack"] = "Lộ trình chặng";
        vi["Roadmap_ViewManage"] = "Quản lý mục tiêu";
        vi["Roadmap_ManageRoadmaps"] = "Quản lý lộ trình";
        vi["Roadmap_BtnSelect"] = "Chọn";
        vi["Roadmap_SelectGoal"] = "Chọn làm lộ trình chính";
        vi["Roadmap_DeleteRoadmap"] = "Xóa lộ trình này";
        vi["Roadmap_DeleteConfirmTitle"] = "Xác nhận xóa lộ trình";
        vi["Roadmap_DeleteConfirmMessage"] = "Bạn có chắc chắn muốn xóa lộ trình này không? Tất cả các mốc học tập và tiến trình liên kết sẽ bị xóa vĩnh viễn.";
        vi["Roadmap_ResetProgress"] = "Đặt lại tiến độ";
        vi["Roadmap_ResetConfirmTitle"] = "Xác nhận đặt lại tiến trình";
        vi["Roadmap_ResetConfirmMessage"] = "Bạn có chắc chắn muốn xóa toàn bộ lịch sử tiến trình của lộ trình này không? Tất cả các bài học sẽ được đặt lại về 0% và khóa lại như ban đầu.";
        vi["Roadmap_ResetProgressSuccess"] = "Đã xóa lịch sử và đặt lại tiến trình lộ trình về 0%.";
        vi["Roadmap_ClearInactive"] = "Xóa lộ trình cũ";
        vi["Roadmap_ClearInactiveTooltip"] = "Xóa tất cả các lộ trình cũ không còn kích hoạt";
        vi["Roadmap_ClearInactiveConfirmTitle"] = "Xác nhận xóa lịch sử lộ trình";
        vi["Roadmap_ClearInactiveConfirmMessage"] = "Bạn có chắc chắn muốn xóa tất cả các lộ trình cũ không còn hoạt động không? Lộ trình đang hoạt động sẽ được giữ nguyên.";
        vi["Roadmap_ClearInactiveSuccess"] = "Đã xóa thành công {0} lộ trình cũ khỏi lịch sử.";
        vi["Roadmap_ClearAll"] = "Xóa tất cả";
        vi["Roadmap_ClearAllConfirmTitle"] = "Xác nhận xóa toàn bộ";
        vi["Roadmap_ClearAllConfirmMessage"] = "Bạn có chắc chắn muốn xóa tất cả các lộ trình trong lịch sử không? Hành động này không thể hoàn tác.";
        vi["Roadmap_ClearAllSuccess"] = "Đã xóa toàn bộ lộ trình thành công.";
        vi["Roadmap_TargetWords"] = "Từ vựng / Mục tiêu";
        vi["Roadmap_MasteryProgress"] = "Mức độ thành thạo";
        vi["Roadmap_EaseFactor"] = "Hệ số ghi nhớ SM-2 (EF)";
        vi["Roadmap_QuickStart"] = "Khởi tạo nhanh theo mục tiêu chuẩn";
        vi["Roadmap_QuickStartToeicTitle"] = "TOEIC 750+ Tăng tốc";
        vi["Roadmap_QuickStartToeicDesc"] = "12 tuần • 450 ➔ 750 điểm • Trọng tâm từ vựng & ngữ pháp Part 5-7";
        vi["Roadmap_QuickStartIeltsTitle"] = "IELTS 6.5+ Academic";
        vi["Roadmap_QuickStartIeltsDesc"] = "16 tuần • 5.0 ➔ 6.5 Band • Academic Word List & Collocations";
        vi["Roadmap_QuickStartVstepTitle"] = "VSTEP B2 Chuẩn bậc 4";
        vi["Roadmap_QuickStartVstepDesc"] = "10 tuần • B1 ➔ B2 • Kỹ năng giao tiếp và từ vựng học thuật";
        vi["Roadmap_Phase"] = "Giai đoạn";
        vi["Roadmap_Help_Title"] = "Trợ giúp: Lộ trình học thích ứng";
        vi["Roadmap_NodeType_VocabularySet"] = "Bộ từ vựng";
        vi["Roadmap_NodeType_GrammarPoint"] = "Điểm ngữ pháp";
        vi["Roadmap_NodeType_MockTest"] = "Bài thi thử";
        vi["Roadmap_NodeType_Checkpoint"] = "Kiểm tra mốc";
        vi["Roadmap_Pace_OnTrack"] = "Đúng tiến độ";
        vi["Roadmap_Pace_Ahead"] = "Vượt tiến độ";
        vi["Roadmap_Pace_Behind"] = "Cần tăng tốc";
        vi["Roadmap_ItemsPerDay"] = "{0} mục/ngày";
        vi["Roadmap_EstimatedPacePreview"] = "Dự kiến: ~{0} mục/ngày trong {1} tuần ({2} giai đoạn)";
        vi["Roadmap_MarkCompletedOffline"] = "Đánh dấu hoàn thành (tự học)";

        // ==========================================
        // Roadmap — en-US (English)
        // ==========================================
        // Interactive Learning Roadmap
        en["Roadmap_Title"] = "Interactive Learning Roadmap";
        en["Roadmap_Subtitle"] = "Adaptive study pathway, skill tree visualization, and SM-2/FSRS retention integration";
        en["Roadmap_CreateGoal"] = "New Roadmap";
        en["Roadmap_ExamTarget"] = "Exam Target";
        en["Roadmap_CurrentScore"] = "Current Score";
        en["Roadmap_TargetScore"] = "Target Score";
        en["Roadmap_DurationWeeks"] = "Duration (Weeks)";
        en["Roadmap_GenerateButton"] = "Generate Adaptive Roadmap";
        en["Roadmap_DaysRemaining"] = "Days Left";
        en["Roadmap_OverallProgress"] = "Overall Mastery";
        en["Roadmap_MasteredNodes"] = "Mastered Nodes";
        en["Roadmap_NodeStatus_Locked"] = "Locked";
        en["Roadmap_NodeStatus_Available"] = "Ready to Learn";
        en["Roadmap_NodeStatus_InProgress"] = "In Progress";
        en["Roadmap_NodeStatus_Mastered"] = "Mastered";
        en["Roadmap_ActionLearn"] = "Learn Now";
        en["Roadmap_EmptyState"] = "No Active Learning Roadmap";
        en["Roadmap_EmptyStateDesc"] = "Select your target exam (TOEIC, IELTS, VSTEP) to generate an adaptive skill tree tailored to your score goal.";
        en["Roadmap_SelectNodePlaceholder"] = "Select a lesson";
        en["Roadmap_SelectNodeDesc"] = "Click on a node on the progress roadmap to view study content and tests.";
        en["Roadmap_SyncProgress"] = "Sync";
        en["Roadmap_UpNextTitle"] = "Your Next Lesson";
        en["Roadmap_LinkedTopic"] = "Linked Topic";
        en["Roadmap_ViewInVocab"] = "View in Dictionary";
        en["Roadmap_DashboardWidgetTitle"] = "Personalized Learning Roadmap";
        en["Roadmap_ContinueRoadmap"] = "Continue";
        en["Roadmap_ReturnToRoadmap"] = "Return to Roadmap";
        en["Roadmap_ViewTrack"] = "Milestone Track";
        en["Roadmap_ViewManage"] = "Manage Goals";
        en["Roadmap_ManageRoadmaps"] = "Manage Roadmaps";
        en["Roadmap_BtnSelect"] = "Select";
        en["Roadmap_SelectGoal"] = "Set as active roadmap";
        en["Roadmap_DeleteRoadmap"] = "Delete this Roadmap";
        en["Roadmap_DeleteConfirmTitle"] = "Confirm Delete Roadmap";
        en["Roadmap_DeleteConfirmMessage"] = "Are you sure you want to delete this roadmap? All learning milestones and progress will be permanently removed.";
        en["Roadmap_ResetProgress"] = "Reset Progress";
        en["Roadmap_ResetConfirmTitle"] = "Confirm Reset Progress";
        en["Roadmap_ResetConfirmMessage"] = "Are you sure you want to clear all progress history for this roadmap? All lessons will be reset to 0% and locked as initially configured.";
        en["Roadmap_ResetProgressSuccess"] = "Successfully cleared progress history and reset roadmap to 0%.";
        en["Roadmap_ClearInactive"] = "Clear Inactive";
        en["Roadmap_ClearInactiveTooltip"] = "Delete all inactive historical roadmaps";
        en["Roadmap_ClearInactiveConfirmTitle"] = "Confirm Clear Inactive History";
        en["Roadmap_ClearInactiveConfirmMessage"] = "Are you sure you want to delete all past inactive roadmaps? Your currently active roadmap will be kept.";
        en["Roadmap_ClearInactiveSuccess"] = "Successfully deleted {0} inactive roadmaps from history.";
        en["Roadmap_ClearAll"] = "Clear All";
        en["Roadmap_ClearAllConfirmTitle"] = "Confirm Clear All Roadmaps";
        en["Roadmap_ClearAllConfirmMessage"] = "Are you sure you want to delete all roadmaps in your history? This action cannot be undone.";
        en["Roadmap_ClearAllSuccess"] = "Successfully cleared all roadmaps.";
        en["Roadmap_TargetWords"] = "Target Words / Goals";
        en["Roadmap_MasteryProgress"] = "Mastery Progress";
        en["Roadmap_EaseFactor"] = "SM-2 Memory Factor (EF)";
        en["Roadmap_QuickStart"] = "Quick Start from Standard Targets";
        en["Roadmap_QuickStartToeicTitle"] = "TOEIC 750+ Accelerator";
        en["Roadmap_QuickStartToeicDesc"] = "12 weeks • 450 ➔ 750 pts • Core vocab & grammar for Part 5-7";
        en["Roadmap_QuickStartIeltsTitle"] = "IELTS 6.5+ Academic";
        en["Roadmap_QuickStartIeltsDesc"] = "16 weeks • 5.0 ➔ 6.5 Band • Academic Word List & Collocations";
        en["Roadmap_QuickStartVstepTitle"] = "VSTEP B2 Standard Level 4";
        en["Roadmap_QuickStartVstepDesc"] = "10 weeks • B1 ➔ B2 • Communication & academic vocabulary";
        en["Roadmap_Phase"] = "Phase";
        en["Roadmap_Help_Title"] = "Quick Help: Adaptive Roadmap";
        en["Roadmap_NodeType_VocabularySet"] = "Vocabulary Set";
        en["Roadmap_NodeType_GrammarPoint"] = "Grammar Rule";
        en["Roadmap_NodeType_MockTest"] = "Practice Test";
        en["Roadmap_NodeType_Checkpoint"] = "Checkpoint";
        en["Roadmap_Pace_OnTrack"] = "On Track";
        en["Roadmap_Pace_Ahead"] = "Ahead of Pace";
        en["Roadmap_Pace_Behind"] = "Needs Focus";
        en["Roadmap_ItemsPerDay"] = "{0} items/day";
        en["Roadmap_EstimatedPacePreview"] = "Estimated: ~{0} items/day over {1} weeks ({2} phases)";
        en["Roadmap_MarkCompletedOffline"] = "Mark Completed (Offline)";
    }
}
