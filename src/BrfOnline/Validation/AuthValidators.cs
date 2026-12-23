using BrfOnline.Dtos;
using FluentValidation;

namespace BrfOnline.Validation;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email wajib diisi.")
            .EmailAddress().WithMessage("Format email tidak valid.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Kata sandi wajib diisi.");
    }
}

public sealed class VerifyOtpRequestValidator : AbstractValidator<VerifyOtpRequest>
{
    public VerifyOtpRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email wajib diisi.")
            .EmailAddress().WithMessage("Format email tidak valid.");

        RuleFor(x => x.Otp)
            .NotEmpty().WithMessage("Kode OTP wajib diisi.")
            .Length(6).WithMessage("Kode OTP harus 6 digit.")
            .Matches("^[0-9]{6}$").WithMessage("Kode OTP harus berupa 6 digit angka.");
    }
}

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email wajib diisi.")
            .EmailAddress().WithMessage("Format email tidak valid.");
    }
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email wajib diisi.")
            .EmailAddress().WithMessage("Format email tidak valid.");

        RuleFor(x => x.Otp)
            .NotEmpty().WithMessage("Kode OTP wajib diisi.")
            .Length(6).WithMessage("Kode OTP harus 6 digit.")
            .Matches("^[0-9]{6}$").WithMessage("Kode OTP harus berupa 6 digit angka.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Kata sandi baru wajib diisi.")
            .MinimumLength(6).WithMessage("Kata sandi baru minimal 6 karakter.");
    }
}
