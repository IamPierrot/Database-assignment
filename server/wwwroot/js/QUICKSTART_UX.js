// Quick Start Guide for UX Enhancements

// ==================== STEP 1: Update _MobileLayout.cshtml ====================
// Add these two lines in the <head> section after the other CSS links:
// <link rel="stylesheet" href="~/css/animations.css" />
// <link rel="stylesheet" href="~/css/ux-components.css" />

// Add this line before the closing </body> tag:
// <script src="~/js/ux-enhancements.js"></script>

// ==================== STEP 2: Update Category.cshtml form submission ====================
// Replace the existing form submission with:

document.getElementById('form-new-category').onsubmit = async (e) => {
    e.preventDefault();
    const btn = e.target.querySelector('button[type="submit"]');
    const loading = UX.showLoadingState(btn);
    
    try {
        const iconInput = document.querySelector('input[name="catIcon"]:checked');
        const payload = {
            categoryName: document.getElementById('catName').value,
            icon: iconInput ? iconInput.value : 'fa-solid fa-money-bill-wave',
            budgetId: document.getElementById('catBudget').value ? parseInt(document.getElementById('catBudget').value) : null
        };
        
        const res = await apiClient.fetch('/categories', { method: 'POST', body: JSON.stringify(payload) });
        
        if (res.ok) {
            UX.showToast('Category created successfully!', 'success');
            setTimeout(() => {
                window.location.href = '/App/Category';
            }, 1500);
        } else {
            UX.showToast('Failed to create category', 'error');
        }
    } catch (error) {
        console.error('Error:', error);
        UX.showToast('An error occurred', 'error');
    } finally {
        loading.restore();
    }
};

// ==================== STEP 3: Update AddTransaction.cshtml ====================
// Replace the form submission with:

document.getElementById('form-add-trans').onsubmit = async (e) => {
    e.preventDefault();
    const btn = e.target.querySelector('button[type="submit"]');
    const loading = UX.showLoadingState(btn);
    
    try {
        const payload = {
            amount: parseFloat(document.getElementById('tAmount').value),
            note: document.getElementById('tNote').value,
            transType: document.getElementById('tType').value,
            accountId: parseInt(document.getElementById('tAccount').value),
            date: new Date().toISOString()
        };
        
        const tid = document.getElementById('tCateType').value;
        if (!tid) {
            UX.showToast('Please select a detail category', 'warning');
            return;
        }

        const res = await apiClient.fetch('/transactions', { 
            method: 'POST', 
            body: JSON.stringify(payload) 
        });

        if (res.ok) {
            const tr = await res.json();
            const linkRes = await apiClient.fetch(`/transactions/${tr.transactionId}/categories/${tid}`, { 
                method: 'POST' 
            });

            if (linkRes.ok) {
                UX.showToast('Transaction saved successfully!', 'success');
                setTimeout(() => {
                    window.location.href = "/App/Activity";
                }, 1500);
            }
        } else {
            UX.showToast('Failed to save transaction', 'error');
        }
    } catch (error) {
        console.error('Error:', error);
        UX.showToast('An error occurred', 'error');
    } finally {
        loading.restore();
    }
};

// ==================== STEP 4: Update AddAccount.cshtml ====================
// Replace the form submissions with:

document.getElementById('add-account-form').onsubmit = async (e) => {
    e.preventDefault();
    const btn = e.target.querySelector('button[type="submit"]');
    const loading = UX.showLoadingState(btn);
    
    try {
        const payload = {
            accountName: document.getElementById('accountName').value.trim(),
            accTypeId: parseInt(document.getElementById('accTypeId').value)
        };

        const res = await apiClient.fetch('/accounts', { method: 'POST', body: JSON.stringify(payload) });
        if (res.ok) {
            UX.showToast('Account created successfully!', 'success');
            setTimeout(() => {
                window.location.href = '/App/Profile';
            }, 1500);
        } else {
            const err = await res.json();
            UX.showToast(err.message || 'Failed to create account', 'error');
        }
    } catch (error) {
        console.error('Error:', error);
        UX.showToast('An error occurred', 'error');
    } finally {
        loading.restore();
    }
};

// ==================== STEP 5: Add data-animate to elements ====================
// Add data-animate attribute to elements you want to animate on scroll:

<div class="cate-card" data-animate><!-- content --></div>
<div class="trans-card" data-animate><!-- content --></div>
<div class="item-card" data-animate><!-- content --></div>

// ==================== STEP 6: Add tooltips ====================
// Add data-tooltip to elements:

<button class="btn-primary" data-tooltip="Create a new transaction">
    Add Transaction
</button>

// ==================== QUICK CHECKLIST ====================

☐ Add animations.css to _MobileLayout.cshtml
☐ Add ux-components.css to _MobileLayout.cshtml  
☐ Add ux-enhancements.js to _MobileLayout.cshtml
☐ Update Category form submissions with UX feedback
☐ Update AddTransaction form submissions with UX feedback
☐ Update AddAccount form submissions with UX feedback
☐ Update Profile form submissions with UX feedback
☐ Add data-animate to card elements
☐ Add data-tooltip to buttons
☐ Test loading states
☐ Test toast notifications
☐ Test animations across all pages

// ==================== BROWSER SUPPORT ====================

✅ Chrome/Edge 90+
✅ Firefox 88+
✅ Safari 15+
✅ Mobile Chrome/Safari

// ==================== ACCESSIBILITY ====================

✅ Respects prefers-reduced-motion
✅ Focus visible outlines
✅ Semantic HTML maintained
✅ ARIA labels compatible
✅ Keyboard navigation supported
