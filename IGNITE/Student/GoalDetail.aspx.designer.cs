namespace IGNITE.Student
{
    public partial class GoalDetail
    {
        protected global::System.Web.UI.WebControls.Literal litBreadcrumbTitle;
        protected global::System.Web.UI.HtmlControls.HtmlAnchor lnkEditGoal;
        protected global::System.Web.UI.WebControls.Button btnPauseGoal;
        protected global::System.Web.UI.WebControls.Button btnCompleteGoal;
        protected global::System.Web.UI.WebControls.Literal litGoalTitle;
        protected global::System.Web.UI.WebControls.Literal litGoalSubtitle;
        protected global::System.Web.UI.WebControls.Literal litProgressPct;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl goalProgressBar;
        protected global::System.Web.UI.WebControls.Literal litDeadline;
        protected global::System.Web.UI.WebControls.Literal litDaysLeft;
        protected global::System.Web.UI.WebControls.Literal litStatus;
        protected global::System.Web.UI.WebControls.Literal litSpecific;
        protected global::System.Web.UI.WebControls.Literal litMeasurable;
        protected global::System.Web.UI.WebControls.Literal litAchievable;
        protected global::System.Web.UI.WebControls.Literal litRelevant;
        protected global::System.Web.UI.WebControls.Repeater rptRelatedTasks;
        protected global::System.Web.UI.WebControls.Panel pnlNoRelatedTasks;
        protected global::System.Web.UI.WebControls.Literal litMilestoneSummary;
        protected global::System.Web.UI.WebControls.Literal litMilestonePct;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl milestoneProgressFill;
        protected global::System.Web.UI.WebControls.Panel pnlManualMilestonesSection;
        protected global::System.Web.UI.WebControls.Literal litManualMilestoneCount;
        protected global::System.Web.UI.WebControls.TextBox txtNewMilestone;
        protected global::System.Web.UI.WebControls.TextBox txtMilestoneDueDate;
        protected global::System.Web.UI.WebControls.Button btnAddMilestone;
        protected global::System.Web.UI.WebControls.Repeater rptMilestones;
        protected global::System.Web.UI.WebControls.Panel pnlMajorTaskMilestonesSection;
        protected global::System.Web.UI.WebControls.Literal litMajorTaskCount;
        protected global::System.Web.UI.WebControls.Repeater rptMajorTaskMilestones;
        protected global::System.Web.UI.WebControls.Panel pnlNoMilestones;
        protected global::System.Web.UI.WebControls.Panel pnlGoalReadyHint;
        protected global::System.Web.UI.WebControls.Literal litXPReward;
        protected global::System.Web.UI.WebControls.DropDownList ddlExistingTask;
        protected global::System.Web.UI.WebControls.CheckBox chkLinkAsMilestone;
        protected global::System.Web.UI.WebControls.Button btnConfirmLinkTask;
    }
}
