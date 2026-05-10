#include <signal.h>
#include <stdio.h>
#include <unistd.h>

int main(void)
{
    printf("Before sending SIGUSR1\n");
    kill(getpid(), SIGUSR1);
    printf("After sending SIGUSR1\n");

    return 0;
}
