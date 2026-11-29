namespace IGNITE.Student
{
    public partial class Habits
    {
        protected global::System.Web.UI.WebControls.Literal litFirstName;
        protected global::System.Web.UI.WebControls.TextBox txtHabitSearch;
        protected global::System.Web.UI.WebControls.DropDownList ddlCategoryFilter;
        protected global::System.Web.UI.WebControls.DropDownList ddlFrequencyFilter;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl completionRingProgress;
        protected global::System.Web.UI.WebControls.Literal litCompletionPct;
        protected global::System.Web.UI.WebControls.Literal litCompletionRatio;
        protected global::System.Web.UI.WebControls.Literal litActiveCount;
        protected global::System.Web.UI.WebControls.Literal litCategoryCount;
        protected global::System.Web.UI.WebControls.Literal litBestStreak;
        protected global::System.Web.UI.WebControls.Literal litQuestPotential;
        protected global::System.Web.UI.WebControls.LinkButton tabActive;
        protected global::System.Web.UI.WebControls.LinkButton tabArchived;
        protected global::System.Web.UI.WebControls.LinkButton tabHistory;
        protected global::System.Web.UI.WebControls.Panel pnlActiveTab;
        protected global::System.Web.UI.WebControls.Repeater rptActiveHabits;
        protected global::System.Web.UI.WebControls.Panel pnlNoActiveHabits;
        protected global::System.Web.UI.WebControls.Panel pnlArchivedTab;
        protected global::System.Web.UI.WebControls.Repeater rptArchivedHabits;
        protected global::System.Web.UI.WebControls.Panel pnlNoArchivedHabits;
        protected global::System.Web.UI.WebControls.Panel pnlHistoryTab;
        protected global::System.Web.UI.WebControls.Repeater rptHabitHistory;
        protected global::System.Web.UI.WebControls.Panel pnlNoHistory;
        protected global::System.Web.UI.WebControls.TextBox txtNewHabitName;
        protected global::System.Web.UI.WebControls.DropDownList ddlNewHabitCategory;
        protected global::System.Web.UI.WebControls.DropDownList ddlNewHabitType;
        protected global::System.Web.UI.WebControls.TextBox txtNewHabitTarget;
        protected global::System.Web.UI.WebControls.TextBox txtNewHabitUnit;
        protected global::System.Web.UI.WebControls.DropDownList ddlNewHabitFrequency;
        protected global::System.Web.UI.WebControls.TextBox txtNewScheduledDays;
        protected global::System.Web.UI.WebControls.Button btnSaveNewHabit;
        protected global::System.Web.UI.WebControls.HiddenField hfEditHabitId;
        protected global::System.Web.UI.WebControls.TextBox txtEditHabitName;
        protected global::System.Web.UI.WebControls.DropDownList ddlEditHabitCategory;
        protected global::System.Web.UI.WebControls.TextBox txtEditHabitTarget;
        protected global::System.Web.UI.WebControls.TextBox txtEditHabitUnit;
        protected global::System.Web.UI.WebControls.DropDownList ddlEditHabitFrequency;
        protected global::System.Web.UI.WebControls.TextBox txtEditScheduledDays;
        protected global::System.Web.UI.WebControls.Button btnSaveEditHabit;
    }
}
