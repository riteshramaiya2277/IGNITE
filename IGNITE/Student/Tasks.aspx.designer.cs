namespace IGNITE.Student
{
    public partial class Tasks
    {
        protected global::System.Web.UI.WebControls.LinkButton tabAll;
        protected global::System.Web.UI.WebControls.LinkButton tabPending;
        protected global::System.Web.UI.WebControls.LinkButton tabProgress;
        protected global::System.Web.UI.WebControls.LinkButton tabCompleted;
        protected global::System.Web.UI.WebControls.LinkButton tabOverdue;
        protected global::System.Web.UI.WebControls.TextBox txtTaskSearch;
        protected global::System.Web.UI.WebControls.Repeater rptTasks;
        protected global::System.Web.UI.WebControls.Panel pnlNoTasks;
        protected global::System.Web.UI.WebControls.Literal litTasksCompletedRatio;
        protected global::System.Web.UI.HtmlControls.HtmlGenericControl barRewardsFill;
        protected global::System.Web.UI.WebControls.Literal litTotalTaskXP;
        protected global::System.Web.UI.WebControls.Literal litCompletionRate;
        protected global::System.Web.UI.WebControls.Literal litOnTimeRate;
        protected global::System.Web.UI.WebControls.Literal litTopSubject;
        protected global::System.Web.UI.WebControls.TextBox txtNewTitle;
        protected global::System.Web.UI.WebControls.TextBox txtNewDesc;
        protected global::System.Web.UI.WebControls.DropDownList ddlNewCategory;
        protected global::System.Web.UI.WebControls.DropDownList ddlNewPriority;
        protected global::System.Web.UI.WebControls.TextBox txtNewDueDate;
        protected global::System.Web.UI.WebControls.DropDownList ddlNewGoal;
        protected global::System.Web.UI.WebControls.CheckBox chkNewIsMilestone;
        protected global::System.Web.UI.WebControls.Button btnSaveNewTask;
        protected global::System.Web.UI.WebControls.HiddenField hfEditTaskId;
        protected global::System.Web.UI.WebControls.TextBox txtEditTitle;
        protected global::System.Web.UI.WebControls.TextBox txtEditDesc;
        protected global::System.Web.UI.WebControls.DropDownList ddlEditCategory;
        protected global::System.Web.UI.WebControls.DropDownList ddlEditPriority;
        protected global::System.Web.UI.WebControls.TextBox txtEditDueDate;
        protected global::System.Web.UI.WebControls.DropDownList ddlEditStatus;
        protected global::System.Web.UI.WebControls.DropDownList ddlEditGoal;
        protected global::System.Web.UI.WebControls.CheckBox chkEditIsMilestone;
        protected global::System.Web.UI.WebControls.Button btnSaveEditTask;
    }
}
