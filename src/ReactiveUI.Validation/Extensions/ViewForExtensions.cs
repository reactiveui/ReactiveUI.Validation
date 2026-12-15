// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Extensions;
#else
namespace ReactiveUI.Validation.Extensions;
#endif

/// <summary>Extensions methods associated to <see cref="IViewFor"/> instances.</summary>
[SuppressMessage(
    "Design",
    "SST1703:Use extension block",
    Justification = "The receiver TView is constrained to IViewFor<TViewModel>, and TViewModel must stay on the method because the receiver "
        + "does not mention it. An extension block cannot hold a constraint that refers to a method type parameter.")]
public static class ViewForExtensions
{
    /// <summary>Binds the specified ViewModel property validation to the View property.</summary>
    /// <typeparam name="TView">IViewFor of TViewModel.</typeparam>
    /// <typeparam name="TViewModel">ViewModel type.</typeparam>
    /// <typeparam name="TViewModelProperty">ViewModel property type.</typeparam>
    /// <typeparam name="TViewProperty">View property type.</typeparam>
    /// <param name="view">IViewFor instance.</param>
    /// <param name="viewModel">ViewModel instance. Can be null, used for generic type resolution.</param>
    /// <param name="viewModelProperty">ViewModel property.</param>
    /// <param name="viewProperty">View property to bind the validation message.</param>
    /// <returns>Returns a <see cref="IDisposable"/> object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModelProperty"/> or <paramref name="viewProperty"/> is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [RequiresDynamicCode("WhenAnyValue uses expression trees which require dynamic code generation in AOT scenarios.")]
    [RequiresUnreferencedCode("WhenAnyValue may reference members that could be trimmed in AOT scenarios.")]
    public static IDisposable BindValidation<TView, TViewModel, TViewModelProperty, TViewProperty>(
        this TView view,
        TViewModel? viewModel,
        Expression<Func<TViewModel, TViewModelProperty>> viewModelProperty,
        Expression<Func<TView, TViewProperty>> viewProperty)
        where TView : IViewFor<TViewModel>
        where TViewModel : class, IReactiveObject, IValidatableViewModel =>
        view.BindValidation(viewModel, viewModelProperty, viewProperty, null);

    /// <summary>Binds the specified ViewModel property validation to the View property.</summary>
    /// <typeparam name="TView">IViewFor of TViewModel.</typeparam>
    /// <typeparam name="TViewModel">ViewModel type.</typeparam>
    /// <typeparam name="TViewModelProperty">ViewModel property type.</typeparam>
    /// <typeparam name="TViewProperty">View property type.</typeparam>
    /// <param name="view">IViewFor instance.</param>
    /// <param name="viewModel">ViewModel instance. Can be null, used for generic type resolution.</param>
    /// <param name="viewModelProperty">ViewModel property.</param>
    /// <param name="viewProperty">View property to bind the validation message.</param>
    /// <param name="formatter">
    /// Validation formatter. Defaults to <see cref="SingleLineFormatter"/> when null. In order to override the global
    /// default value, implement <see cref="IValidationTextFormatter{TOut}"/> and register an instance of
    /// IValidationTextFormatter&lt;string&gt; into Splat.Locator.
    /// </param>
    /// <returns>Returns a <see cref="IDisposable"/> object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModelProperty"/> or <paramref name="viewProperty"/> is null.</exception>
    [RequiresDynamicCode("WhenAnyValue uses expression trees which require dynamic code generation in AOT scenarios.")]
    [RequiresUnreferencedCode("WhenAnyValue may reference members that could be trimmed in AOT scenarios.")]
    public static IDisposable BindValidation<TView, TViewModel, TViewModelProperty, TViewProperty>(
        this TView view,
        TViewModel? viewModel,
        Expression<Func<TViewModel, TViewModelProperty>> viewModelProperty,
        Expression<Func<TView, TViewProperty>> viewProperty,
        IValidationTextFormatter<string>? formatter)
        where TView : IViewFor<TViewModel>
        where TViewModel : class, IReactiveObject, IValidatableViewModel
    {
        ArgumentExceptionHelper.ThrowIfNull(viewModelProperty);

        ArgumentExceptionHelper.ThrowIfNull(viewProperty);

        return ValidationBinding.ForProperty(view, viewModelProperty, viewProperty, formatter);
    }

    /// <summary>Binds the overall validation of a ViewModel to a specified View property.</summary>
    /// <typeparam name="TView">IViewFor of TViewModel.</typeparam>
    /// <typeparam name="TViewModel">ViewModel type.</typeparam>
    /// <typeparam name="TViewProperty">View property type.</typeparam>
    /// <param name="view">IViewFor instance.</param>
    /// <param name="viewModel">ViewModel instance. Can be null, used for generic type resolution.</param>
    /// <param name="viewProperty">View property to bind the validation message.</param>
    /// <returns>Returns a <see cref="IDisposable"/> object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewProperty"/> is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [RequiresDynamicCode("WhenAnyValue uses expression trees which require dynamic code generation in AOT scenarios.")]
    [RequiresUnreferencedCode("WhenAnyValue may reference members that could be trimmed in AOT scenarios.")]
    public static IDisposable BindValidation<TView, TViewModel, TViewProperty>(
        this TView view,
        TViewModel? viewModel,
        Expression<Func<TView, TViewProperty>> viewProperty)
        where TView : IViewFor<TViewModel>
        where TViewModel : class, IReactiveObject, IValidatableViewModel =>
        view.BindValidation(viewModel, viewProperty, (IValidationTextFormatter<string>?)null);

    /// <summary>Binds the overall validation of a ViewModel to a specified View property.</summary>
    /// <typeparam name="TView">IViewFor of TViewModel.</typeparam>
    /// <typeparam name="TViewModel">ViewModel type.</typeparam>
    /// <typeparam name="TViewProperty">View property type.</typeparam>
    /// <param name="view">IViewFor instance.</param>
    /// <param name="viewModel">ViewModel instance. Can be null, used for generic type resolution.</param>
    /// <param name="viewProperty">View property to bind the validation message.</param>
    /// <param name="formatter">
    /// Validation formatter. Defaults to <see cref="SingleLineFormatter"/> when null. In order to override the global
    /// default value, implement <see cref="IValidationTextFormatter{TOut}"/> and register an instance of
    /// IValidationTextFormatter&lt;string&gt; into Splat.Locator.
    /// </param>
    /// <returns>Returns a <see cref="IDisposable"/> object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewProperty"/> is null.</exception>
    [RequiresDynamicCode("WhenAnyValue uses expression trees which require dynamic code generation in AOT scenarios.")]
    [RequiresUnreferencedCode("WhenAnyValue may reference members that could be trimmed in AOT scenarios.")]
    public static IDisposable BindValidation<TView, TViewModel, TViewProperty>(
        this TView view,
        TViewModel? viewModel,
        Expression<Func<TView, TViewProperty>> viewProperty,
        IValidationTextFormatter<string>? formatter)
        where TView : IViewFor<TViewModel>
        where TViewModel : class, IReactiveObject, IValidatableViewModel
    {
        ArgumentExceptionHelper.ThrowIfNull(viewProperty);

        return ValidationBinding.ForViewModel<TView, TViewModel, TViewProperty>(view, viewProperty, formatter);
    }

    /// <summary>Binds a <see cref="ValidationHelper" /> from a ViewModel to a specified View property.</summary>
    /// <typeparam name="TView">IViewFor of TViewModel.</typeparam>
    /// <typeparam name="TViewModel">ViewModel type.</typeparam>
    /// <typeparam name="TViewProperty">View property type.</typeparam>
    /// <param name="view">IViewFor instance.</param>
    /// <param name="viewModel">ViewModel instance. Can be null, used for generic type resolution.</param>
    /// <param name="viewModelHelperProperty">ViewModel's ValidationHelper property.</param>
    /// <param name="viewProperty">View property to bind the validation message.</param>
    /// <returns>Returns a <see cref="IDisposable"/> object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModelHelperProperty"/> or <paramref name="viewProperty"/> is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [RequiresDynamicCode("WhenAnyValue uses expression trees which require dynamic code generation in AOT scenarios.")]
    [RequiresUnreferencedCode("WhenAnyValue may reference members that could be trimmed in AOT scenarios.")]
    public static IDisposable BindValidation<TView, TViewModel, TViewProperty>(
        this TView view,
        TViewModel? viewModel,
        Expression<Func<TViewModel?, ValidationHelper?>> viewModelHelperProperty,
        Expression<Func<TView, TViewProperty>> viewProperty)
        where TView : IViewFor<TViewModel>
        where TViewModel : class, IReactiveObject, IValidatableViewModel =>
        view.BindValidation(viewModel, viewModelHelperProperty, viewProperty, null);

    /// <summary>Binds a <see cref="ValidationHelper" /> from a ViewModel to a specified View property.</summary>
    /// <typeparam name="TView">IViewFor of TViewModel.</typeparam>
    /// <typeparam name="TViewModel">ViewModel type.</typeparam>
    /// <typeparam name="TViewProperty">View property type.</typeparam>
    /// <param name="view">IViewFor instance.</param>
    /// <param name="viewModel">ViewModel instance. Can be null, used for generic type resolution.</param>
    /// <param name="viewModelHelperProperty">ViewModel's ValidationHelper property.</param>
    /// <param name="viewProperty">View property to bind the validation message.</param>
    /// <param name="formatter">
    /// Validation formatter. Defaults to <see cref="SingleLineFormatter"/> when null. In order to override the global
    /// default value, implement <see cref="IValidationTextFormatter{TOut}"/> and register an instance of
    /// IValidationTextFormatter&lt;string&gt; into Splat.Locator.
    /// </param>
    /// <returns>Returns a <see cref="IDisposable"/> object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModelHelperProperty"/> or <paramref name="viewProperty"/> is null.</exception>
    [RequiresDynamicCode("WhenAnyValue uses expression trees which require dynamic code generation in AOT scenarios.")]
    [RequiresUnreferencedCode("WhenAnyValue may reference members that could be trimmed in AOT scenarios.")]
    public static IDisposable BindValidation<TView, TViewModel, TViewProperty>(
        this TView view,
        TViewModel? viewModel,
        Expression<Func<TViewModel?, ValidationHelper?>> viewModelHelperProperty,
        Expression<Func<TView, TViewProperty>> viewProperty,
        IValidationTextFormatter<string>? formatter)
        where TView : IViewFor<TViewModel>
        where TViewModel : class, IReactiveObject, IValidatableViewModel
    {
        ArgumentExceptionHelper.ThrowIfNull(viewModelHelperProperty);

        ArgumentExceptionHelper.ThrowIfNull(viewProperty);

        return ValidationBinding.ForValidationHelperProperty(view, viewModelHelperProperty, viewProperty, formatter);
    }

    /// <summary>Binds the validation state of a ViewModel property to a View property of any type, for example a color.</summary>
    /// <typeparam name="TView">IViewFor of TViewModel.</typeparam>
    /// <typeparam name="TViewModel">ViewModel type.</typeparam>
    /// <typeparam name="TViewModelProperty">ViewModel property type.</typeparam>
    /// <typeparam name="TViewProperty">View property type.</typeparam>
    /// <param name="view">IViewFor instance.</param>
    /// <param name="viewModel">ViewModel instance. Can be null, used for generic type resolution.</param>
    /// <param name="viewModelProperty">ViewModel property.</param>
    /// <param name="viewProperty">View property to set from the validation state.</param>
    /// <param name="selector">Converts the validation state into the value to set on the view property.</param>
    /// <returns>Returns a <see cref="IDisposable"/> object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModelProperty"/>, <paramref name="viewProperty"/> or <paramref name="selector"/> is null.</exception>
    /// <remarks>
    /// This has its own name, not a <c>BindValidation</c> overload, because a <c>null</c> formatter argument in existing
    /// calls would become ambiguous with a <c>null</c> selector. When a property has several validations, the selector
    /// receives the first invalid state, or the first state when all are valid.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [RequiresDynamicCode("WhenAnyValue uses expression trees which require dynamic code generation in AOT scenarios.")]
    [RequiresUnreferencedCode("WhenAnyValue may reference members that could be trimmed in AOT scenarios.")]
    public static IDisposable BindValidationState<TView, TViewModel, TViewModelProperty, TViewProperty>(
        this TView view,
        TViewModel? viewModel,
        Expression<Func<TViewModel, TViewModelProperty>> viewModelProperty,
        Expression<Func<TView, TViewProperty>> viewProperty,
        Func<IValidationState, TViewProperty> selector)
        where TView : IViewFor<TViewModel>
        where TViewModel : class, IReactiveObject, IValidatableViewModel =>
        ValidationBinding.ForPropertyState(view, viewModelProperty, viewProperty, selector);

    /// <summary>Binds the validation state of a <see cref="ValidationHelper" /> to a View property of any type, for example a color.</summary>
    /// <typeparam name="TView">IViewFor of TViewModel.</typeparam>
    /// <typeparam name="TViewModel">ViewModel type.</typeparam>
    /// <typeparam name="TViewProperty">View property type.</typeparam>
    /// <param name="view">IViewFor instance.</param>
    /// <param name="viewModel">ViewModel instance. Can be null, used for generic type resolution.</param>
    /// <param name="viewModelHelperProperty">ViewModel's ValidationHelper property.</param>
    /// <param name="viewProperty">View property to set from the validation state.</param>
    /// <param name="selector">Converts the validation state into the value to set on the view property.</param>
    /// <returns>Returns a <see cref="IDisposable"/> object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModelHelperProperty"/>, <paramref name="viewProperty"/> or <paramref name="selector"/> is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [RequiresDynamicCode("WhenAnyValue uses expression trees which require dynamic code generation in AOT scenarios.")]
    [RequiresUnreferencedCode("WhenAnyValue may reference members that could be trimmed in AOT scenarios.")]
    public static IDisposable BindValidationState<TView, TViewModel, TViewProperty>(
        this TView view,
        TViewModel? viewModel,
        Expression<Func<TViewModel?, ValidationHelper?>> viewModelHelperProperty,
        Expression<Func<TView, TViewProperty>> viewProperty,
        Func<IValidationState, TViewProperty> selector)
        where TView : IViewFor<TViewModel>
        where TViewModel : class, IReactiveObject, IValidatableViewModel =>
        ValidationBinding.ForValidationHelperState(view, viewModelHelperProperty, viewProperty, selector);
}
